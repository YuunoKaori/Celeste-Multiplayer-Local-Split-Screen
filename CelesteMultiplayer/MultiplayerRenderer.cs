using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    public static class MultiplayerRenderer
    {
        private static VirtualRenderTarget[] playerViewports = new VirtualRenderTarget[4];
        private static bool initialized = false;

        // Reflection fields to access private/internal Level state for effects
        private static System.Reflection.FieldInfo glitchTimerField = typeof(Level).GetField("glitchTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static System.Reflection.FieldInfo glitchSeedField = typeof(Level).GetField("glitchSeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static System.Reflection.FieldInfo flashField = typeof(Level).GetField("flash", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static System.Reflection.FieldInfo flashColorField = typeof(Level).GetField("flashColor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static System.Reflection.FieldInfo lastColorGradeField = typeof(Level).GetField("lastColorGrade", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static System.Reflection.FieldInfo colorGradeEaseField = typeof(Level).GetField("colorGradeEase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        public static void Load()
        {
            On.Celeste.Level.Render += OnLevelRender;
        }

        public static void Unload()
        {
            On.Celeste.Level.Render -= OnLevelRender;
            DisposeTargets();
        }

        private static void EnsureTargets()
        {
            if (initialized) return;
            for (int i = 0; i < 4; i++)
                playerViewports[i] = VirtualContent.CreateRenderTarget($"mp-viewport-{i}", 320, 180);
            initialized = true;
        }

        private static void DisposeTargets()
        {
            if (!initialized) return;
            for (int i = 0; i < 4; i++)
            {
                playerViewports[i]?.Dispose();
                playerViewports[i] = null!;
            }
            initialized = false;
        }

        /// <summary>
        /// Sets both the Level.Camera and GameplayRenderer.Camera to the target position.
        /// GameplayRenderer.Begin() uses GameplayRenderer.Camera.Matrix for the SpriteBatch,
        /// so we MUST update it for each viewport or all viewports render the same camera.
        /// </summary>
        private static void SetCameraForPlayer(Level level, Player player)
        {
            Vector2 camPos = player.Position - new Vector2(160, 90);
            camPos.X = Calc.Clamp(camPos.X, level.Bounds.Left, Math.Max(level.Bounds.Left, level.Bounds.Right - 320));
            camPos.Y = Calc.Clamp(camPos.Y, level.Bounds.Top, Math.Max(level.Bounds.Top, level.Bounds.Bottom - 180));
            camPos += level.ShakeVector;
            camPos = camPos.Floor();

            level.Camera.Position = camPos;
            // This is the critical line - GameplayRenderer.Render() calls Begin() 
            // which uses GameplayRenderer.Camera.Matrix for the draw transform
            level.GameplayRenderer.Camera.Position = camPos;
        }

        private static void DrawSplitCross(int sw, int sh, int viewports, int thickness)
        {
            int hw = sw / 2;
            int hh = sh / 2;
            int half = thickness / 2;
            Color black = Color.Black;

            if (viewports == 2)
            {
                Draw.Rect(0, hh - half, sw, thickness, black);
                return;
            }

            if (viewports == 3)
            {
                Draw.Rect(hw - half, 0, thickness, hh, black);
                Draw.Rect(0, hh - half, sw, thickness, black);
                return;
            }

            Draw.Rect(hw - half, 0, thickness, sh, black);
            Draw.Rect(0, hh - half, sw, thickness, black);
        }

        private static bool wasTransitioning = false;

        private static Player FindAlivePlayerForSlot(int slot)
        {
            foreach (var p in PlayerSpawning.Players)
            {
                if (PlayerSpawning.GetPlayerIndex(p) == slot && p != null && p.Scene != null)
                    return p;
            }
            return null;
        }

        private static Player FindAnyAlivePlayer()
        {
            foreach (var p in PlayerSpawning.Players)
            {
                if (p != null && p.Scene != null)
                    return p;
            }
            return null;
        }

        private static void OnLevelRender(On.Celeste.Level.orig_Render orig, Level self)
        {
            // Use Settings.PlayerCount instead of Players.Count so the split screen layout NEVER shifts!
            int targetPlayerCount = CelesteMultiplayerModule.Settings.PlayerCount;
            bool useSplit = CelesteMultiplayerModule.Settings.SplitScreen && targetPlayerCount > 1;

            if (self.Transitioning != wasTransitioning)
            {
                wasTransitioning = self.Transitioning;
            }

            if (!useSplit || self.Transitioning || PlayerSpawning.IsTransitionLocked)
            {
                if (PlayerSpawning.Players.Count > 1 && !self.Transitioning && !PlayerSpawning.IsTransitionLocked)
                    CenterCameraOnAllPlayers(self);
                orig(self);
                return;
            }

            // --- Split-screen path ---
            EnsureTargets();

            int viewports = Math.Min(targetPlayerCount, 4);
            var gd = Engine.Instance.GraphicsDevice;
            Vector2 savedLevelCam = self.Camera.Position;
            Vector2 savedGameplayCam = self.GameplayRenderer.Camera.Position;

            // Render each player's viewport
            for (int i = 0; i < viewports; i++)
            {
                Player player = FindAlivePlayerForSlot(i);

                // During transition or if slot empty, spectate any alive player
                if (player == null)
                    player = FindAnyAlivePlayer();

                if (player == null || player.Scene == null)
                {
                    gd.SetRenderTarget(playerViewports[i]);
                    gd.Clear(Color.Black);
                    continue; 
                }

                // Set camera to follow THIS player
                SetCameraForPlayer(self, player);

                // Recalculate camera-dependent rendering stages for this player's camera
                self.Displacement.BeforeRender(self);
                self.Lighting.BeforeRender(self);
                self.Background.BeforeRender(self);
                self.Foreground.BeforeRender(self);

                // Render gameplay into GameplayBuffers.Gameplay
                gd.SetRenderTarget(GameplayBuffers.Gameplay);
                gd.Clear(Color.Transparent);
                self.GameplayRenderer.Render(self);
                self.Lighting.Render(self);

                // Compose scene into this player's viewport
                gd.SetRenderTarget(playerViewports[i]);
                gd.Clear(self.BackgroundColor);
                self.Background.Render(self);
                Distort.Render((RenderTarget2D)GameplayBuffers.Gameplay,
                               (RenderTarget2D)GameplayBuffers.Displacement,
                               self.Displacement.HasDisplacement(self));
                self.Bloom.Apply(playerViewports[i], self);
                self.Foreground.Render(self);

                // Apply glitch effect to the viewport if active
                if (glitchTimerField != null && glitchSeedField != null)
                {
                    float glitchTimer = (float)glitchTimerField.GetValue(self);
                    float glitchSeed = (float)glitchSeedField.GetValue(self);
                    if (glitchTimer > 0f)
                    {
                        Glitch.Apply(playerViewports[i], glitchTimer * 2f, glitchSeed, (float)Math.PI * 2f);
                    }
                }
            }

            // Restore cameras
            self.Camera.Position = savedLevelCam;
            self.GameplayRenderer.Camera.Position = savedGameplayCam;

            // Set up color grading effect for final composition
            Effect colorGradeEffect = null;
            if (lastColorGradeField != null && colorGradeEaseField != null)
            {
                string lastColorGrade = (string)lastColorGradeField.GetValue(self);
                float colorGradeEase = (float)colorGradeEaseField.GetValue(self);

                MTexture orDefault = GFX.ColorGrades.GetOrDefault(lastColorGrade, GFX.ColorGrades["none"]);
                MTexture orDefault2 = GFX.ColorGrades.GetOrDefault(self.Session.ColorGrade, GFX.ColorGrades["none"]);
                if (colorGradeEase > 0f && orDefault != orDefault2)
                {
                    ColorGrade.Set(orDefault, orDefault2, colorGradeEase);
                }
                else
                {
                    ColorGrade.Set(orDefault2);
                }
                colorGradeEffect = ColorGrade.Effect;
            }

            // Composite viewports to screen backbuffer using Engine.ScreenMatrix for correct scaling
            gd.SetRenderTarget(null);
            gd.Clear(Color.Black);
            gd.Viewport = Engine.Viewport;

            Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque,
                SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, colorGradeEffect, Engine.ScreenMatrix);

            int sw = 1920;
            int sh = 1080;
            int hw = sw / 2;
            int hh = sh / 2;

            if (viewports == 2)
            {
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[0],
                    new Rectangle(0, 0, sw, hh), Color.White); // Top half full width
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[1],
                    new Rectangle(0, hh, sw, hh), Color.White); // Bottom half full width
            }
            else if (viewports == 3)
            {
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[0],
                    new Rectangle(0, 0, hw, hh), Color.White); // Top left
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[1],
                    new Rectangle(hw, 0, hw, hh), Color.White); // Top right
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[2],
                    new Rectangle(0, hh, sw, hh), Color.White); // Bottom full width
            }
            else // 4
            {
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[0],
                    new Rectangle(0, 0, hw, hh), Color.White);
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[1],
                    new Rectangle(hw, 0, hw, hh), Color.White);
                Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[2],
                    new Rectangle(0, hh, hw, hh), Color.White);
                if (viewports >= 4)
                    Draw.SpriteBatch.Draw((RenderTarget2D)playerViewports[3],
                        new Rectangle(hw, hh, hw, hh), Color.White);
            }

            Draw.SpriteBatch.End();

            // --- Black cross divider between viewports ---
            Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Engine.ScreenMatrix);

            DrawSplitCross(sw, sh, viewports, 4);

            Draw.SpriteBatch.End();

            // Draw full screen flash effect if active
            if (flashField != null && flashColorField != null)
            {
                float flash = (float)flashField.GetValue(self);
                Color flashColor = (Color)flashColorField.GetValue(self);
                if (flash > 0f)
                {
                    Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                        SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Engine.ScreenMatrix);
                    Draw.Rect(0, 0, sw, sh, flashColor * flash);
                    Draw.SpriteBatch.End();
                }
            }

            // Draw HUD and wipes over everything (shared)
            self.HudRenderer.Render(self);
            if (self.Wipe != null) self.Wipe.Render(self);
            if (self.HiresSnow != null) self.HiresSnow.Render(self);
        }

        private static void CenterCameraOnAllPlayers(Level level)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            foreach (var p in PlayerSpawning.Players)
            {
                if (p == null) continue;
                minX = Math.Min(minX, p.Position.X);
                maxX = Math.Max(maxX, p.Position.X);
                minY = Math.Min(minY, p.Position.Y);
                maxY = Math.Max(maxY, p.Position.Y);
            }

            Vector2 cam = new Vector2((minX + maxX) / 2f - 160f, (minY + maxY) / 2f - 90f);
            cam.X = Calc.Clamp(cam.X, level.Bounds.Left, Math.Max(level.Bounds.Left, level.Bounds.Right - 320));
            cam.Y = Calc.Clamp(cam.Y, level.Bounds.Top, Math.Max(level.Bounds.Top, level.Bounds.Bottom - 180));
            cam = cam.Floor();
            level.Camera.Position = cam;
            level.GameplayRenderer.Camera.Position = cam;
        }
    }
}
