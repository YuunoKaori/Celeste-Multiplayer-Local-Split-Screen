using System;
using Celeste.Mod;
using Celeste.Mod.CelesteMultiplayer;
using Microsoft.Xna.Framework.Input;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    public static class MultiplayerInput
    {
        private const int MAX_PLAYERS = 6;
        private const int INVALID_GAMEPAD = 99;

        public class PlayerInputOverride
        {
            public VirtualIntegerAxis MoveX = null!;
            public VirtualIntegerAxis MoveY = null!;
            public VirtualIntegerAxis GliderMoveY = null!;
            public VirtualJoystick Aim = null!;
            public VirtualJoystick Feather = null!;
            public VirtualButton Jump = null!;
            public VirtualButton Dash = null!;
            public VirtualButton Talk = null!;
            public VirtualButton Grab = null!;
            public VirtualButton CrouchDash = null!;
            public VirtualButton MenuConfirm = null!;
            public VirtualButton MenuCancel = null!;

            public static PlayerInputOverride CreateForPlayer(int playerIndex, PlayerControlProfile profile)
            {
                var pio = new PlayerInputOverride();

                Binding left = BindingFrom(profile.MoveLeft);
                Binding right = BindingFrom(profile.MoveRight);
                Binding up = BindingFrom(profile.MoveUp);
                Binding down = BindingFrom(profile.MoveDown);
                Binding jump = BindingFrom(profile.Jump);
                Binding dash = BindingFrom(profile.Dash);
                Binding talk = BindingFrom(profile.Talk);
                Binding grab = BindingFrom(profile.Grab);
                Binding crouchDash = BindingFrom(profile.CrouchDash);
                Binding menuConfirm = BindingFrom(profile.Jump);
                Binding menuCancel = BindingFrom(profile.Dash);

                int gamepadIndex = profile.GetGamepadIndex();
                bool useGamepad = gamepadIndex >= 0 && InputDeviceHelper.IsGamepadConnected(gamepadIndex);
                int virtualGamepad = useGamepad ? gamepadIndex : INVALID_GAMEPAD;

                if (useGamepad && Settings.Instance != null)
                {
                    AddControllerDefaults(left, Settings.Instance.Left);
                    AddControllerDefaults(right, Settings.Instance.Right);
                    AddControllerDefaults(up, Settings.Instance.Up);
                    AddControllerDefaults(down, Settings.Instance.Down);
                    AddControllerDefaults(jump, Settings.Instance.Jump);
                    AddControllerDefaults(dash, Settings.Instance.Dash);
                    AddControllerDefaults(grab, Settings.Instance.Grab);
                    AddControllerDefaults(talk, Settings.Instance.Talk);
                    AddControllerDefaults(crouchDash, Settings.Instance.DemoDash);
                    AddControllerDefaults(menuConfirm, Settings.Instance.Confirm);
                    AddControllerDefaults(menuCancel, Settings.Instance.Cancel);
                }

                MergeButtonBinding(menuConfirm, profile.Talk);
                MergeButtonBinding(menuCancel, profile.CrouchDash);

                pio.MoveX = new VirtualIntegerAxis(left, right, virtualGamepad, 0.3f);
                pio.MoveY = new VirtualIntegerAxis(up, down, virtualGamepad, 0.7f);
                pio.GliderMoveY = new VirtualIntegerAxis(up, down, virtualGamepad, 0.3f);
                pio.Aim = new VirtualJoystick(up, down, left, right, virtualGamepad, 0.25f);
                pio.Feather = new VirtualJoystick(up, down, left, right, virtualGamepad, 0.25f);
                pio.Jump = new VirtualButton(jump, virtualGamepad, 0.08f, 0.2f);
                pio.Dash = new VirtualButton(dash, virtualGamepad, 0.08f, 0.2f);
                pio.Talk = new VirtualButton(talk, virtualGamepad, 0.08f, 0.2f);
                pio.Grab = new VirtualButton(grab, virtualGamepad, 0f, 0.2f);
                pio.CrouchDash = new VirtualButton(crouchDash, virtualGamepad, 0.08f, 0.2f);
                pio.MenuConfirm = new VirtualButton(menuConfirm, virtualGamepad, 0.08f, 0.2f);
                pio.MenuCancel = new VirtualButton(menuCancel, virtualGamepad, 0.08f, 0.2f);

                return pio;
            }

            private static void MergeButtonBinding(Binding target, ButtonBinding source)
            {
                if (source == null)
                    return;

                foreach (Keys key in source.Keys)
                    target.Add(key);
                foreach (Buttons button in source.Buttons)
                    target.Add(button);
            }

            private static void AddControllerDefaults(Binding target, Binding source)
            {
                if (source?.Controller != null)
                    target.Controller.AddRange(source.Controller);
            }

            private static Binding BindingFrom(ButtonBinding bb)
            {
                var binding = new Binding();
                if (bb == null)
                    return binding;

                foreach (Keys key in bb.Keys)
                    binding.Add(key);
                foreach (Buttons button in bb.Buttons)
                    binding.Add(button);

                return binding;
            }

            public void SaveCurrent()
            {
                MoveX = Input.MoveX;
                MoveY = Input.MoveY;
                GliderMoveY = Input.GliderMoveY;
                Aim = Input.Aim;
                Feather = Input.Feather;
                Jump = Input.Jump;
                Dash = Input.Dash;
                Talk = Input.Talk;
                Grab = Input.Grab;
                CrouchDash = Input.CrouchDash;
                MenuConfirm = Input.MenuConfirm;
                MenuCancel = Input.MenuCancel;
            }

            public void Restore()
            {
                Input.MoveX = MoveX;
                Input.MoveY = MoveY;
                Input.GliderMoveY = GliderMoveY;
                Input.Aim = Aim;
                Input.Feather = Feather;
                Input.Jump = Jump;
                Input.Dash = Dash;
                Input.Talk = Talk;
                Input.Grab = Grab;
                Input.CrouchDash = CrouchDash;
                Input.MenuConfirm = MenuConfirm;
                Input.MenuCancel = MenuCancel;
            }
        }

        public static PlayerInputOverride[] Overrides = new PlayerInputOverride[MAX_PLAYERS];
        private static PlayerInputOverride originalInputs = new PlayerInputOverride();
        private static bool initialized = false;

        public static void Load()
        {
            On.Celeste.Player.Update += OnPlayerUpdate;
        }

        public static void Unload()
        {
            On.Celeste.Player.Update -= OnPlayerUpdate;
            ReloadInputOverrides();
        }

        public static void ReloadInputOverrides()
        {
            initialized = false;
            Array.Clear(Overrides, 0, Overrides.Length);
        }

        public static void WithPlayerInput(int playerIndex, Action action)
        {
            if (playerIndex >= 0 && playerIndex < Overrides.Length && Overrides[playerIndex] != null)
            {
                originalInputs.SaveCurrent();
                Overrides[playerIndex].Restore();
                try
                {
                    action();
                }
                finally
                {
                    originalInputs.Restore();
                }
                return;
            }

            action();
        }

        public static T WithPlayerInput<T>(int playerIndex, Func<T> action)
        {
            if (playerIndex >= 0 && playerIndex < Overrides.Length && Overrides[playerIndex] != null)
            {
                originalInputs.SaveCurrent();
                Overrides[playerIndex].Restore();
                try
                {
                    return action();
                }
                finally
                {
                    originalInputs.Restore();
                }
            }

            return action();
        }

        public static void InitializeInputOverrides()
        {
            if (initialized) return;

            try
            {
                if (MInput.GamePads == null) return;
            }
            catch { return; }

            initialized = true;
            Logger.Log(LogLevel.Info, "CelesteMultiplayer", "Initializing input overrides from settings");

            for (int i = 0; i < MAX_PLAYERS; i++)
            {
                try
                {
                    PlayerControlProfile profile = CelesteMultiplayerModule.Settings.GetPlayerProfile(i);
                    Overrides[i] = PlayerInputOverride.CreateForPlayer(i, profile);
                }
                catch (Exception ex)
                {
                    Logger.Log(LogLevel.Error, "CelesteMultiplayer", $"Failed to create input override for player {i}: {ex}");
                }
            }
        }

        private static void OnPlayerUpdate(On.Celeste.Player.orig_Update orig, Player self)
        {
            InitializeInputOverrides();

            int index = PlayerSpawning.GetPlayerIndex(self);
            if (index >= 0 && index < Overrides.Length && Overrides[index] != null)
            {
                originalInputs.SaveCurrent();
                Overrides[index].Restore();
            }

            PlayerSpawning.CurrentUpdatingPlayer = self;
            try
            {
                orig(self);
                PlayerSpawning.RefreshPlayerVisuals(self);
            }
            finally
            {
                PlayerSpawning.CurrentUpdatingPlayer = null;
                if (index >= 0 && index < Overrides.Length && Overrides[index] != null)
                {
                    originalInputs.Restore();
                }
            }
        }
    }
}
