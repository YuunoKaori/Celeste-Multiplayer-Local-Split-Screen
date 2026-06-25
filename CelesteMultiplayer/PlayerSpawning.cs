using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    public static class PlayerSpawning
    {
        public static List<Player> Players = new();
        public static Dictionary<Player, int> PlayerIndices = new();
        public static Player CurrentUpdatingPlayer = null;
        public static bool IsTransitionLocked => _pendingExtraRespawn;
        public static bool IsTransitionActive => _pendingExtraRespawn;

        private static string lastRoomName = "";
        private static bool _pendingExtraRespawn = false;
        private static bool _sawLevelTransitioning = false;
        private static Player _transitionLeader = null;
        private static int _transitionLeaderSlot = 0;
        private static Player _enginePlayer = null;
        private static float _postRespawnCooldown = 0f;

        private static Vector2 _savedActionSpeed;
        private static Facings _savedActionFacing;
        private static int _savedActionState;
        private static string _savedActionAnim = "";
        private static float _savedActionSpriteRate = 1f;

        private const float PostRespawnTransitionCooldown = 0.75f;

        private static Hook? _trailAddHook;

        private delegate void TrailAddDelegate(Entity entity, Color color, float duration, bool frozenUpdate, bool useRawDeltaTime);

        public static void Load()
        {
            TransitionSafety.Load();
            TalkDialogue.Load();
            InstallTrailManagerHook();
            On.Celeste.Level.LoadLevel += OnLoadLevel;
            On.Celeste.Level.Update += OnLevelUpdate;
            On.Celeste.Level.TransitionTo += OnLevelTransitionTo;
            On.Celeste.Level.EnforceBounds += OnEnforceBounds;
            On.Celeste.Player.Added += OnPlayerAdded;
            On.Celeste.Player.Removed += OnPlayerRemoved;
            On.Celeste.PlayerHair.Render += OnPlayerHairRender;
            On.Celeste.Level.UnloadLevel += OnUnloadLevel;
            On.Celeste.Player.Die += OnPlayerDie;
            On.Celeste.PlayerDeadBody.End += OnPlayerDeadBodyEnd;

            On.Celeste.Solid.HasPlayerRider += OnSolidHasPlayerRider;
            On.Celeste.Solid.GetPlayerRider += OnSolidGetPlayerRider;
            On.Celeste.Solid.HasPlayerOnTop += OnSolidHasPlayerOnTop;
            On.Celeste.Solid.GetPlayerOnTop += OnSolidGetPlayerOnTop;
            On.Celeste.Solid.HasPlayerClimbing += OnSolidHasPlayerClimbing;
            On.Celeste.Solid.GetPlayerClimbing += OnSolidGetPlayerClimbing;
            On.Celeste.JumpThru.HasPlayerRider += OnJumpThruHasPlayerRider;
            On.Celeste.JumpThru.GetPlayerRider += OnJumpThruGetPlayerRider;
        }

        private static void InstallTrailManagerHook()
        {
            MethodInfo? method = typeof(TrailManager).GetMethod(
                "Add",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(Entity), typeof(Color), typeof(float), typeof(bool), typeof(bool) },
                null);

            if (method == null)
                return;

            _trailAddHook = new Hook(method, typeof(PlayerSpawning).GetMethod(nameof(OnTrailManagerAddImpl), BindingFlags.Static | BindingFlags.NonPublic)!);
        }

        private static void UninstallTrailManagerHook()
        {
            _trailAddHook?.Dispose();
            _trailAddHook = null;
        }

        public static void Unload()
        {
            TransitionSafety.Unload();
            TalkDialogue.Unload();
            UninstallTrailManagerHook();
            On.Celeste.Level.LoadLevel -= OnLoadLevel;
            On.Celeste.Level.Update -= OnLevelUpdate;
            On.Celeste.Level.TransitionTo -= OnLevelTransitionTo;
            On.Celeste.Level.EnforceBounds -= OnEnforceBounds;
            On.Celeste.Player.Added -= OnPlayerAdded;
            On.Celeste.Player.Removed -= OnPlayerRemoved;
            On.Celeste.PlayerHair.Render -= OnPlayerHairRender;
            On.Celeste.Level.UnloadLevel -= OnUnloadLevel;
            On.Celeste.Player.Die -= OnPlayerDie;
            On.Celeste.PlayerDeadBody.End -= OnPlayerDeadBodyEnd;

            On.Celeste.Solid.HasPlayerRider -= OnSolidHasPlayerRider;
            On.Celeste.Solid.GetPlayerRider -= OnSolidGetPlayerRider;
            On.Celeste.Solid.HasPlayerOnTop -= OnSolidHasPlayerOnTop;
            On.Celeste.Solid.GetPlayerOnTop -= OnSolidGetPlayerOnTop;
            On.Celeste.Solid.HasPlayerClimbing -= OnSolidHasPlayerClimbing;
            On.Celeste.Solid.GetPlayerClimbing -= OnSolidGetPlayerClimbing;
            On.Celeste.JumpThru.HasPlayerRider -= OnJumpThruHasPlayerRider;
            On.Celeste.JumpThru.GetPlayerRider -= OnJumpThruGetPlayerRider;

            Players.Clear();
            PlayerIndices.Clear();
            lastRoomName = "";
            CurrentUpdatingPlayer = null;
            ResetTransitionState();
        }

        private static void ResetTransitionState()
        {
            _pendingExtraRespawn = false;
            _sawLevelTransitioning = false;
            _transitionLeader = null;
            _transitionLeaderSlot = 0;
            _enginePlayer = null;
            _savedActionAnim = "";
        }

        public static Player ResolveEnginePlayer(Player self)
        {
            if (self != null && self.Scene != null && self.Collider != null)
                return self;

            if (_enginePlayer != null && _enginePlayer.Scene != null)
                return _enginePlayer;

            if (Engine.Scene is Level level)
            {
                Player tracked = level.Tracker.GetEntity<Player>();
                if (tracked != null && tracked.Scene != null)
                    return tracked;
            }

            return self!;
        }

        private static void EnsureEnginePlayerPersistent(Player enginePlayer)
        {
            if (enginePlayer != null && !enginePlayer.TagCheck(Tags.Persistent))
                enginePlayer.AddTag(Tags.Persistent);
        }

        private static void EnsureEnginePlayerInScene(Level level, Player enginePlayer)
        {
            if (enginePlayer == null)
                return;

            EnsureEnginePlayerPersistent(enginePlayer);

            if (enginePlayer.Scene == null)
            {
                level.Add(enginePlayer);
                level.Entities.UpdateLists();
                PromoteLeaderInTracker(level, enginePlayer);
                Log("[Transition] Re-added engine player to scene after LoadLevel.");
            }
        }
        private static bool IsPlayerOnGround(Player player)
        {
            if (player == null || player.Scene == null || player.Dead)
                return false;

            return player.OnGround() && player.Speed.Y >= 0f;
        }

        private static void SavePlayerActionState(Player player)
        {
            if (player == null)
                return;

            _savedActionSpeed = player.Speed;
            _savedActionFacing = player.Facing;
            _savedActionState = player.StateMachine.State;
            _savedActionAnim = player.Sprite?.CurrentAnimationID ?? "";
            _savedActionSpriteRate = player.Sprite?.Rate ?? 1f;
        }

        private static void ApplyPlayerActionState(Player extra)
        {
            extra.Speed = _savedActionSpeed;
            extra.Facing = _savedActionFacing;
            extra.StateMachine.State = _savedActionState;

            if (!string.IsNullOrEmpty(_savedActionAnim) && extra.Sprite != null)
            {
                extra.Sprite.Play(_savedActionAnim);
                extra.Sprite.Rate = _savedActionSpriteRate;
            }
        }

        private static void Log(string message)
        {
            Logger.Log(LogLevel.Info, "CelesteMultiplayer", message);
        }

        public static int GetPlayerIndex(Player player)
        {
            if (player != null && PlayerIndices.TryGetValue(player, out int index))
                return index;
            return -1;
        }

        public static Player? GetEnginePlayerForTalkRestore()
        {
            return _enginePlayer ?? GetPlayer1(requireScene: false);
        }

        private static Player GetPlayer1(bool requireScene = true)
        {
            if (_enginePlayer != null && (!requireScene || _enginePlayer.Scene != null))
                return _enginePlayer;

            foreach (var p in Players)
            {
                if (GetPlayerIndex(p) == 0 && (!requireScene || p.Scene != null))
                    return p;
            }
            return null;
        }

        private static void RemoveExtraPlayerFromLevel(Level level, Player p)
        {
            p.Active = false;
            p.Collidable = false;
            p.Visible = false;
            Players.Remove(p);
            PlayerIndices.Remove(p);
            if (p.Scene != null)
                level.Remove(p);
        }

        private static Player CreateExtraPlayer(Level level, Vector2 position, int index, bool copyActionState)
        {
            Player extraPlayer = new Player(position, PlayerSpriteMode.MadelineNoBackpack);
            extraPlayer.IntroType = Player.IntroTypes.None;
            extraPlayer.RemoveTag(Tags.Persistent);

            level.Add(extraPlayer);
            if (copyActionState)
                ApplyPlayerActionState(extraPlayer);

            if (!Players.Contains(extraPlayer)) Players.Add(extraPlayer);
            PlayerIndices[extraPlayer] = index;
            UpdatePlayerVisuals(extraPlayer);
            return extraPlayer;
        }

        public static void RefreshPlayerVisuals(Player player)
        {
            UpdatePlayerVisuals(player);
        }

        public static void RefreshAllPlayerVisuals()
        {
            foreach (Player player in Players)
                UpdatePlayerVisuals(player);

            if (Engine.Scene is Level level)
            {
                foreach (Player player in level.Tracker.GetEntities<Player>())
                    UpdatePlayerVisuals(player);
            }
        }

        private static void UpdatePlayerVisuals(Player player)
        {
            int index = GetPlayerIndex(player);
            if (index < 0)
            {
                player.OverrideHairColor = null;
                return;
            }

            player.OverrideHairColor = PlayerColorPalette.GetPlayerHairColor(index);
        }

        private static Vector2 GetSafeSpawnPosition(Level level, Player leader)
        {
            return leader.Position;
        }

        private static void SpawnAllMissingPlayers(Level level, Player leader, int leaderSlot, bool copyActionState)
        {
            int targetCount = CelesteMultiplayerModule.Settings.PlayerCount;
            PlayerIndices[leader] = leaderSlot;
            Vector2 spawnPos = leader.Position;

            for (int i = 0; i < targetCount; i++)
            {
                if (i == leaderSlot)
                    continue;

                bool slotTaken = false;
                foreach (var kvp in PlayerIndices)
                {
                    if (kvp.Value == i && kvp.Key.Scene != null)
                    {
                        slotTaken = true;
                        break;
                    }
                }
                if (!slotTaken)
                    CreateExtraPlayer(level, spawnPos, i, copyActionState);
            }
        }

        private static void PrepareEngineTransition(Level level)
        {
            Player triggerer = _transitionLeader;
            Player enginePlayer = GetPlayer1(requireScene: false) ?? level.Tracker.GetEntity<Player>();
            if (enginePlayer == null)
                return;

            _enginePlayer = enginePlayer;
            EnsureEnginePlayerPersistent(enginePlayer);
            enginePlayer.Active = true;
            enginePlayer.Collidable = true;
            enginePlayer.Visible = true;

            Player actionSource = triggerer ?? enginePlayer;
            SavePlayerActionState(actionSource);

            if (triggerer != null && triggerer != enginePlayer)
            {
                Log($"[Transition] Moving engine P0 from {enginePlayer.Position} to triggerer P{_transitionLeaderSlot} at {triggerer.Position}");
                enginePlayer.Position = triggerer.Position;
                enginePlayer.Speed = triggerer.Speed;
            }

            var toRemove = new List<Player>();
            foreach (Player p in level.Tracker.GetEntities<Player>())
            {
                if (p != enginePlayer)
                    toRemove.Add(p);
            }

            foreach (var p in toRemove)
                RemoveExtraPlayerFromLevel(level, p);

            level.Entities.UpdateLists();
            PromoteLeaderInTracker(level, enginePlayer);

            Players.Clear();
            Players.Add(enginePlayer);
            PlayerIndices[enginePlayer] = 0;

            Log($"[Transition] Engine P0 kept. Removed {toRemove.Count} extras. scenePlayers={level.Tracker.GetEntities<Player>().Count}");
        }

        private static void CleanupDuplicatePlayers(Level level, Player leader)
        {
            foreach (Player p in level.Tracker.GetEntities<Player>())
            {
                if (p != leader)
                    p.RemoveSelf();
            }
        }

        private static Player _enforceBoundsPlayer = null;

        private static void ClampPlayerToBounds(Level self, Player player)
        {
            Rectangle bounds = self.Bounds;

            if (player.Left < bounds.Left)
            {
                player.Left = bounds.Left;
                player.OnBoundsH();
            }
            if (player.Right > bounds.Right)
            {
                player.Right = bounds.Right;
                player.OnBoundsH();
            }
            if (player.Top < bounds.Top)
            {
                player.Top = bounds.Top;
                player.OnBoundsV();
            }
            if (player.Bottom > bounds.Bottom)
            {
                player.Bottom = bounds.Bottom;
                player.OnBoundsV();
            }
        }

        private static void OnEnforceBounds(On.Celeste.Level.orig_EnforceBounds orig, Level self, Player player)
        {
            _enforceBoundsPlayer = player;

            // After respawn, extras often land on transition edges; clamp them instead of re-triggering.
            if (_postRespawnCooldown > 0f && GetPlayerIndex(player) > 0)
            {
                ClampPlayerToBounds(self, player);
                return;
            }

            orig(self, player);
        }

        private static Player FindTransitionLeader(Level level, Vector2 direction)
        {
            if (CurrentUpdatingPlayer != null && CurrentUpdatingPlayer.Scene != null)
                return CurrentUpdatingPlayer;

            if (_enforceBoundsPlayer != null && _enforceBoundsPlayer.Scene != null && IsPlayerAtTransitionEdge(level, _enforceBoundsPlayer, direction))
                return _enforceBoundsPlayer;

            Rectangle bounds = level.Bounds;
            foreach (Player p in level.Tracker.GetEntities<Player>())
            {
                if (IsPlayerAtTransitionEdge(level, p, direction))
                    return p;
            }

            return GetPlayer1() ?? level.Tracker.GetEntity<Player>();
        }

        private static bool IsPlayerAtTransitionEdge(Level level, Player p, Vector2 direction)
        {
            Rectangle bounds = level.Bounds;
            if (direction.X < 0f && p.Left <= bounds.Left + 2f)
                return true;
            if (direction.X > 0f && p.Right >= bounds.Right - 2f)
                return true;
            if (direction.Y < 0f && p.CenterY <= bounds.Top + 16f)
                return true;
            if (direction.Y > 0f && p.Bottom >= bounds.Bottom - 2f)
                return true;
            return false;
        }

        private static void PromoteLeaderInTracker(Level level, Player leader)
        {
            if (leader == null)
                return;

            var trackerPlayers = level.Tracker.GetEntities<Player>();
            if (trackerPlayers.Contains(leader) && trackerPlayers[0] != leader)
            {
                trackerPlayers.Remove(leader);
                trackerPlayers.Insert(0, leader);
            }
        }

        private static void FinishTransitionRespawn(Level self)
        {
            if (self.Transitioning)
                return;

            Player enginePlayer = _enginePlayer ?? self.Tracker.GetEntity<Player>() ?? GetPlayer1();
            if (enginePlayer == null || enginePlayer.Scene == null)
            {
                Log("[Transition] Respawn aborted: engine player missing from scene.");
                ResetTransitionState();
                return;
            }

            if (!IsPlayerOnGround(enginePlayer))
                return;

            _enginePlayer = enginePlayer;

            int sceneCount = self.Tracker.GetEntities<Player>().Count;
            if (sceneCount > 1)
            {
                foreach (Player p in self.Tracker.GetEntities<Player>())
                {
                    if (p != enginePlayer)
                        p.RemoveSelf();
                }
                self.Entities.UpdateLists();
            }

            SavePlayerActionState(enginePlayer);

            Players.Clear();
            Players.Add(enginePlayer);
            PlayerIndices[enginePlayer] = 0;
            SpawnAllMissingPlayers(self, enginePlayer, 0, copyActionState: true);
            Log($"[Transition] P{_transitionLeaderSlot} landed. Respawned extras at {enginePlayer.Position}. Total: {Players.Count}");

            _postRespawnCooldown = PostRespawnTransitionCooldown;
            ResetTransitionState();
        }

        private static void OnLevelUpdate(On.Celeste.Level.orig_Update orig, Level self)
        {
            if (_pendingExtraRespawn && _enginePlayer != null)
                EnsureEnginePlayerInScene(self, _enginePlayer);

            orig(self);

            if (_postRespawnCooldown > 0f)
                _postRespawnCooldown -= Engine.DeltaTime;

            if (_pendingExtraRespawn)
            {
                if (self.Transitioning)
                    _sawLevelTransitioning = true;
                else if (_sawLevelTransitioning)
                    FinishTransitionRespawn(self);
            }
        }

        private static void OnUnloadLevel(On.Celeste.Level.orig_UnloadLevel orig, Level self)
        {
            if (!_pendingExtraRespawn)
            {
                Players.Clear();
                PlayerIndices.Clear();
                lastRoomName = "";
            }
            orig(self);
        }

        private static void OnLevelTransitionTo(On.Celeste.Level.orig_TransitionTo orig, Level self, LevelData next, Vector2 direction)
        {
            if (_pendingExtraRespawn)
            {
                Log("[Level.TransitionTo] Ignored duplicate transition request.");
                return;
            }

            _transitionLeader = FindTransitionLeader(self, direction);
            _transitionLeaderSlot = GetPlayerIndex(_transitionLeader);
            if (_transitionLeaderSlot < 0)
                _transitionLeaderSlot = 0;

            Log($"[Level.TransitionTo] Room transition starting. Triggerer=P{_transitionLeaderSlot} dir={direction} scenePlayers={self.Tracker.GetEntities<Player>().Count}");

            PrepareEngineTransition(self);

            Log($"[Level.TransitionTo] After cleanup, scenePlayers={self.Tracker.GetEntities<Player>().Count} engine={_enginePlayer != null}");

            _pendingExtraRespawn = true;
            _sawLevelTransitioning = false;

            orig(self, next, direction);
        }

        private static void OnLoadLevel(On.Celeste.Level.orig_LoadLevel orig, Level self, Player.IntroTypes playerIntro, bool isFromLoader)
        {
            bool isRoomTransition = _pendingExtraRespawn || self.Transitioning;

            if (isRoomTransition)
            {
                Log($"[LoadLevel] TRANSITION mode. Players before orig: {Players.Count}, scenePlayers={self.Tracker.GetEntities<Player>().Count}");
                orig(self, playerIntro, isFromLoader);

                if (self.Session != null)
                    lastRoomName = self.Session.Level;

                Player enginePlayer = _enginePlayer ?? self.Tracker.GetEntity<Player>() ?? GetPlayer1(requireScene: false);
                if (enginePlayer != null)
                {
                    _enginePlayer = enginePlayer;
                    EnsureEnginePlayerInScene(self, enginePlayer);
                }
                else
                {
                    Log("[LoadLevel] WARNING: engine player missing after transition LoadLevel.");
                }

                Log($"[LoadLevel] TRANSITION loaded. Triggerer was P{_transitionLeaderSlot}. Engine P0 at {enginePlayer?.Position}. scenePlayers={self.Tracker.GetEntities<Player>().Count}");
                return;
            }

            Players.Clear();
            PlayerIndices.Clear();
            ResetTransitionState();

            orig(self, playerIntro, isFromLoader);

            if (self.Session != null)
                lastRoomName = self.Session.Level;

            var mainPlayer = self.Entities.FindFirst<Player>();
            if (mainPlayer != null)
            {
                if (!Players.Contains(mainPlayer)) Players.Add(mainPlayer);
                PlayerIndices[mainPlayer] = 0;
                SpawnAllMissingPlayers(self, mainPlayer, 0, copyActionState: false);
                Log($"[LoadLevel] FRESH load. Spawned {CelesteMultiplayerModule.Settings.PlayerCount} players at {mainPlayer.Position}");
            }
        }

        private static PlayerDeadBody OnPlayerDie(On.Celeste.Player.orig_Die orig, Player self, Vector2 direction, bool evenIfInvincible, bool registerDeathInStats)
        {
            return orig(self, direction, evenIfInvincible, registerDeathInStats);
        }

        private static void OnPlayerDeadBodyEnd(On.Celeste.PlayerDeadBody.orig_End orig, PlayerDeadBody self)
        {
            var mode = CelesteMultiplayerModule.Settings.DeathMode;

            if (mode == MultiplayerDeathMode.OneDeathRestarts)
            {
                orig(self);
                return;
            }

            if (Players.Count > 0)
            {
                int deadIndex = -1;
                var playerField = typeof(PlayerDeadBody).GetField("player", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Player deadPlayer = playerField != null ? (Player)playerField.GetValue(self) : null;

                if (deadPlayer != null && PlayerIndices.TryGetValue(deadPlayer, out int foundIndex))
                    deadIndex = foundIndex;

                // P0 death must use vanilla restart flow; custom respawn creates a new Player
                // while TransitionRoutine still references the old engine instance.
                if (deadIndex == 0)
                {
                    orig(self);
                    return;
                }

                self.RemoveSelf();

                Level level = self.SceneAs<Level>();
                if (level != null && deadIndex != -1)
                {
                    Entity coroutineEntity = new Entity();
                    coroutineEntity.Tag = Tags.Persistent;
                    coroutineEntity.Add(new Coroutine(RespawnPlayerRoutine(level, deadIndex, coroutineEntity)));
                    level.Add(coroutineEntity);
                }
                return;
            }

            orig(self);
        }

        private static IEnumerator RespawnPlayerRoutine(Level level, int playerIndex, Entity hostEntity)
        {
            yield return 5.0f;

            if (Players.Count > 0)
            {
                var alive = new List<Player>();
                foreach (var p in Players)
                {
                    if (p != null && p.Scene != null)
                        alive.Add(p);
                }

                if (alive.Count > 0)
                {
                    Random random = new Random();
                    Player targetPlayer = alive[random.Next(alive.Count)];
                    CreateExtraPlayer(level, targetPlayer.Position + new Vector2(0, -4), playerIndex, copyActionState: false);
                    Audio.Play("event:/char/madeline/revive", targetPlayer.Position);
                }
            }

            hostEntity.RemoveSelf();
        }

        private static void OnPlayerHairRender(On.Celeste.PlayerHair.orig_Render orig, PlayerHair self)
        {
            if (self.Entity is Player player)
            {
                int index = GetPlayerIndex(player);
                if (index >= 0)
                {
                    Color origColor = self.Color;
                    self.Color = PlayerColorPalette.GetPlayerHairColor(index);
                    orig(self);
                    self.Color = origColor;
                    return;
                }
            }
            orig(self);
        }

        private static void OnPlayerAdded(On.Celeste.Player.orig_Added orig, Player self, Scene scene)
        {
            orig(self, scene);
            if (IsTransitionLocked)
                return;
            if (!Players.Contains(self))
                Players.Add(self);
        }

        private static void OnPlayerRemoved(On.Celeste.Player.orig_Removed orig, Player self, Scene scene)
        {
            orig(self, scene);
            Players.Remove(self);
        }

        private static bool OnSolidHasPlayerRider(On.Celeste.Solid.orig_HasPlayerRider orig, Solid self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.IsRiding(self)) return true;
            return false;
        }

        private static Player OnSolidGetPlayerRider(On.Celeste.Solid.orig_GetPlayerRider orig, Solid self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.IsRiding(self)) return p;
            return null;
        }

        private static bool OnSolidHasPlayerOnTop(On.Celeste.Solid.orig_HasPlayerOnTop orig, Solid self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.CollideCheck(self, p.Position + Vector2.UnitY)) return true;
            return false;
        }

        private static Player OnSolidGetPlayerOnTop(On.Celeste.Solid.orig_GetPlayerOnTop orig, Solid self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.CollideCheck(self, p.Position + Vector2.UnitY)) return p;
            return null;
        }

        private static bool OnSolidHasPlayerClimbing(On.Celeste.Solid.orig_HasPlayerClimbing orig, Solid self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.StateMachine.State == 1 && p.CollideCheck(self, p.Position + Vector2.UnitX * (float)p.Facing)) return true;
            return false;
        }

        private static Player OnSolidGetPlayerClimbing(On.Celeste.Solid.orig_GetPlayerClimbing orig, Solid self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.StateMachine.State == 1 && p.CollideCheck(self, p.Position + Vector2.UnitX * (float)p.Facing)) return p;
            return null;
        }

        private static bool OnJumpThruHasPlayerRider(On.Celeste.JumpThru.orig_HasPlayerRider orig, JumpThru self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.IsRiding(self)) return true;
            return false;
        }

        private static Player OnJumpThruGetPlayerRider(On.Celeste.JumpThru.orig_GetPlayerRider orig, JumpThru self)
        {
            foreach (Player p in self.Scene.Tracker.GetEntities<Player>())
                if (p.IsRiding(self)) return p;
            return null;
        }

        private static void OnTrailManagerAddImpl(TrailAddDelegate orig, Entity entity, Color color, float duration, bool frozenUpdate, bool useRawDeltaTime)
        {
            if (entity is Player player)
            {
                int index = GetPlayerIndex(player);
                if (index >= 0)
                    color = PlayerColorPalette.GetPlayerDashColor(index, player.Dashes);
            }

            orig(entity, color, duration, frozenUpdate, useRawDeltaTime);
        }
    }
}
