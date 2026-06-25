using System.Collections;
using System.Reflection;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    internal static class TalkDialogue
    {
        private static Player? _activeTalkPlayer;
        private static FieldInfo? _talkDisableDelayField;

        public static bool IsTalkSessionActive => _activeTalkPlayer != null;

        public static void Load()
        {
            _talkDisableDelayField = typeof(TalkComponent).GetField("disableDelay", BindingFlags.NonPublic | BindingFlags.Instance);
            On.Celeste.TalkComponent.Update += OnTalkComponentUpdate;
            On.Celeste.Textbox.ContinuePressed += OnTextboxContinuePressed;
            On.Celeste.Textbox.Removed += OnTextboxRemoved;
        }

        public static void Unload()
        {
            On.Celeste.TalkComponent.Update -= OnTalkComponentUpdate;
            On.Celeste.Textbox.ContinuePressed -= OnTextboxContinuePressed;
            On.Celeste.Textbox.Removed -= OnTextboxRemoved;
            _activeTalkPlayer = null;
        }

        private static float GetTalkDisableDelay(TalkComponent talk)
        {
            if (_talkDisableDelayField == null)
                return 0f;
            return (float)_talkDisableDelayField.GetValue(talk)!;
        }

        private static bool IsPlayerInTalkRange(TalkComponent talk, Player player)
        {
            if (player == null || player.Dead || talk.Entity == null)
                return false;
            if (_activeTalkPlayer != null && player != _activeTalkPlayer)
                return false;
            if (GetTalkDisableDelay(talk) >= 0.05f)
                return false;
            if (!player.OnGround() || player.StateMachine.State != 0)
                return false;

            Rectangle rect = new Rectangle(
                (int)(talk.Entity.X + talk.Bounds.X),
                (int)(talk.Entity.Y + talk.Bounds.Y),
                talk.Bounds.Width,
                talk.Bounds.Height);

            if (!player.CollideRect(rect))
                return false;
            if (player.Bottom >= talk.Entity.Y + talk.Bounds.Bottom + 4f)
                return false;
            if (talk.PlayerMustBeFacing &&
                Math.Abs(player.X - talk.Entity.X) > 16f &&
                player.Facing != (Facings)Math.Sign(talk.Entity.X - player.X))
                return false;
            if (TalkComponent.PlayerOver != null && TalkComponent.PlayerOver != talk)
                return false;

            return true;
        }

        private static bool IsTalkPressedForPlayer(int playerIndex)
        {
            if (playerIndex >= 0 && playerIndex < MultiplayerInput.Overrides.Length &&
                MultiplayerInput.Overrides[playerIndex] != null)
            {
                return MultiplayerInput.WithPlayerInput(playerIndex, () => Input.Talk.Pressed);
            }

            return playerIndex == 0 && Input.Talk.Pressed;
        }

        private static Player? FindTalkActionPlayer(TalkComponent talk)
        {
            foreach (Player player in talk.Scene.Tracker.GetEntities<Player>())
            {
                if (!IsPlayerInTalkRange(talk, player))
                    continue;

                if (IsTalkPressedForPlayer(PlayerSpawning.GetPlayerIndex(player)))
                    return player;
            }

            return null;
        }

        private static Player? FindTalkDisplayPlayer(TalkComponent talk)
        {
            if (_activeTalkPlayer != null)
            {
                if (IsPlayerInTalkRange(talk, _activeTalkPlayer))
                    return _activeTalkPlayer;
                return null;
            }

            Player? closest = null;
            float closestDist = float.MaxValue;

            foreach (Player player in talk.Scene.Tracker.GetEntities<Player>())
            {
                if (!IsPlayerInTalkRange(talk, player))
                    continue;

                float dist = Vector2.DistanceSquared(player.Position, talk.Entity.Position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = player;
                }
            }

            return closest;
        }

        private static void PromotePlayerInTracker(Scene scene, Player player)
        {
            var trackerPlayers = scene.Tracker.GetEntities<Player>();
            if (trackerPlayers.Contains(player) && trackerPlayers[0] != player)
            {
                trackerPlayers.Remove(player);
                trackerPlayers.Insert(0, player);
            }
        }

        private static void BeginTalkSession(Player player)
        {
            _activeTalkPlayer = player;
        }

        private static void EndTalkSession(Level? level)
        {
            Player? talker = _activeTalkPlayer;
            _activeTalkPlayer = null;

            if (talker != null && talker.Scene != null && !talker.Dead)
            {
                if (talker.StateMachine.State != 0)
                    talker.StateMachine.State = 0;
                talker.Speed = Vector2.Zero;
            }

            if (level != null)
            {
                Player engine = PlayerSpawning.GetEnginePlayerForTalkRestore() ?? level.Tracker.GetEntity<Player>();
                if (engine != null)
                    PromotePlayerInTracker(level, engine);
            }

            if (TalkComponent.PlayerOver != null)
                TalkComponent.PlayerOver = null;
        }

        private static bool HasActiveTextbox(Scene? scene)
        {
            if (scene == null)
                return false;

            foreach (Textbox textbox in scene.Entities.FindAll<Textbox>())
            {
                if (textbox.Scene != null)
                    return true;
            }

            return false;
        }

        private static IEnumerator EndTalkSessionDelayed(Level level, Entity host)
        {
            for (int i = 0; i < 5; i++)
                yield return null;

            if (_activeTalkPlayer == null || HasActiveTextbox(level))
            {
                host.RemoveSelf();
                yield break;
            }

            EndTalkSession(level);
            host.RemoveSelf();
        }

        private static void OnTalkComponentUpdate(On.Celeste.TalkComponent.orig_Update orig, TalkComponent self)
        {
            if (PlayerSpawning.IsTransitionLocked)
            {
                orig(self);
                return;
            }

            if (self.Scene is Level level && level.Transitioning)
            {
                orig(self);
                return;
            }

            if (self.Scene == null || self.Entity == null)
            {
                orig(self);
                return;
            }

            if (IsTalkSessionActive)
            {
                int activeIndex = PlayerSpawning.GetPlayerIndex(_activeTalkPlayer!);
                if (activeIndex >= 0)
                    MultiplayerInput.WithPlayerInput(activeIndex, () => orig(self));
                else
                    orig(self);
                return;
            }

            Player? actionPlayer = FindTalkActionPlayer(self);
            Player? displayPlayer = actionPlayer ?? FindTalkDisplayPlayer(self);

            if (actionPlayer != null)
                BeginTalkSession(actionPlayer);

            if (displayPlayer != null)
            {
                PromotePlayerInTracker(self.Scene, displayPlayer);
                int index = PlayerSpawning.GetPlayerIndex(displayPlayer);
                MultiplayerInput.WithPlayerInput(index, () => orig(self));
                return;
            }

            orig(self);
        }

        private static bool OnTextboxContinuePressed(On.Celeste.Textbox.orig_ContinuePressed orig, Textbox self)
        {
            if (_activeTalkPlayer == null)
                return orig(self);

            int index = PlayerSpawning.GetPlayerIndex(_activeTalkPlayer);
            return MultiplayerInput.WithPlayerInput(index, () => orig(self));
        }

        private static void OnTextboxRemoved(On.Celeste.Textbox.orig_Removed orig, Textbox self, Scene scene)
        {
            orig(self, scene);

            if (_activeTalkPlayer == null)
                return;

            if (HasActiveTextbox(scene))
                return;

            if (scene is Level level)
            {
                Entity host = new Entity();
                host.Add(new Coroutine(EndTalkSessionDelayed(level, host)));
                level.Add(host);
            }
        }
    }
}
