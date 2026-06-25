using Celeste;
using Celeste.Mod;
using Microsoft.Xna.Framework.Input;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    public enum GamepadAssignment
    {
        KeyboardOnly,
        Gamepad1,
        Gamepad2,
        Gamepad3,
        Gamepad4,
    }

    public abstract class PlayerControlProfile
    {
        public GamepadAssignment Gamepad { get; set; } = GamepadAssignment.KeyboardOnly;

        [SettingSubHeader("Teclado")]
        [DefaultButtonBinding(Buttons.DPadLeft, Keys.Left)]
        public ButtonBinding MoveLeft { get; set; } = null!;

        [DefaultButtonBinding(Buttons.DPadRight, Keys.Right)]
        public ButtonBinding MoveRight { get; set; } = null!;

        [DefaultButtonBinding(Buttons.DPadUp, Keys.Up)]
        public ButtonBinding MoveUp { get; set; } = null!;

        [DefaultButtonBinding(Buttons.DPadDown, Keys.Down)]
        public ButtonBinding MoveDown { get; set; } = null!;

        [DefaultButtonBinding(Buttons.A, Keys.C)]
        public ButtonBinding Jump { get; set; } = null!;

        [DefaultButtonBinding(Buttons.X, Keys.X)]
        public ButtonBinding Dash { get; set; } = null!;

        [DefaultButtonBinding(Buttons.LeftShoulder, Keys.Z)]
        public ButtonBinding Grab { get; set; } = null!;

        [DefaultButtonBinding(Buttons.Y, Keys.V)]
        public ButtonBinding Talk { get; set; } = null!;

        [DefaultButtonBinding(Buttons.B, Keys.S)]
        public ButtonBinding CrouchDash { get; set; } = null!;

        public int GetGamepadIndex()
        {
            if (Gamepad == GamepadAssignment.KeyboardOnly)
                return -1;
            return (int)Gamepad - 1;
        }

        public string GetAssignmentLabel()
        {
            if (Gamepad == GamepadAssignment.KeyboardOnly)
                return "Solo teclado";

            return InputDeviceHelper.GetGamepadDisplayName(GetGamepadIndex());
        }

        public void CreateGamepadEntry(TextMenuExt.SubMenu subMenu, bool inGame)
        {
            var labels = InputDeviceHelper.GetGamepadOptionLabels();
            int selected = Calc.Clamp((int)Gamepad, 0, labels.Count - 1);

            subMenu.Add(new TextMenu.Slider("Mando asignado", i => labels[i], selected, 0, labels.Count - 1)
                .Change(i =>
                {
                    Gamepad = (GamepadAssignment)i;
                    MultiplayerInput.ReloadInputOverrides();
                }));
        }
    }

    [SettingSubMenu]
    [SettingName("Jugador 1")]
    public class Player1ControlSettings : PlayerControlProfile
    {
        public Player1ControlSettings() => Gamepad = GamepadAssignment.Gamepad1;
    }

    [SettingSubMenu]
    [SettingName("Jugador 2")]
    public class Player2ControlSettings : PlayerControlProfile
    {
        public Player2ControlSettings() => Gamepad = GamepadAssignment.Gamepad2;
    }

    [SettingSubMenu]
    [SettingName("Jugador 3")]
    public class Player3ControlSettings : PlayerControlProfile
    {
        public Player3ControlSettings() => Gamepad = GamepadAssignment.Gamepad3;
    }

    [SettingSubMenu]
    [SettingName("Jugador 4")]
    public class Player4ControlSettings : PlayerControlProfile
    {
        public Player4ControlSettings() => Gamepad = GamepadAssignment.Gamepad4;
    }

    [SettingSubMenu]
    [SettingName("Jugador 5")]
    public class Player5ControlSettings : PlayerControlProfile
    {
        public Player5ControlSettings() => Gamepad = GamepadAssignment.KeyboardOnly;
    }

    [SettingSubMenu]
    [SettingName("Jugador 6")]
    public class Player6ControlSettings : PlayerControlProfile
    {
        public Player6ControlSettings() => Gamepad = GamepadAssignment.KeyboardOnly;
    }

    [SettingSubMenu]
    [SettingName("Controles")]
    public class ControlsSettings
    {
        [SettingName("Info de mandos")]
        public bool DevicesMenu { get; set; } = true;

        public void CreateDevicesMenuEntry(TextMenuExt.SubMenu subMenu, bool inGame)
        {
            subMenu.Add(new TextMenu.SubHeader("Conecta tus mandos antes de abrir este menu."));
            subMenu.Add(new TextMenu.SubHeader("Celeste detecta hasta 4 mandos fisicos."));
            subMenu.Add(new TextMenu.SubHeader("Asignacion de los 6 jugadores:"));
            AddPlayerAssignmentLine(subMenu, "Jugador 1", Player1);
            AddPlayerAssignmentLine(subMenu, "Jugador 2", Player2);
            AddPlayerAssignmentLine(subMenu, "Jugador 3", Player3);
            AddPlayerAssignmentLine(subMenu, "Jugador 4", Player4);
            AddPlayerAssignmentLine(subMenu, "Jugador 5", Player5);
            AddPlayerAssignmentLine(subMenu, "Jugador 6", Player6);
            subMenu.Add(new TextMenu.SubHeader("Estado de puertos fisicos:"));
            AddGamepadStatusLines(subMenu);
        }

        private static void AddGamepadStatusLines(TextMenuExt.SubMenu subMenu)
        {
            subMenu.Add(new TextMenu.SubHeader("  " + InputDeviceHelper.GetGamepadSlotStatus(0)));
            subMenu.Add(new TextMenu.SubHeader("  " + InputDeviceHelper.GetGamepadSlotStatus(1)));
            subMenu.Add(new TextMenu.SubHeader("  " + InputDeviceHelper.GetGamepadSlotStatus(2)));
            subMenu.Add(new TextMenu.SubHeader("  " + InputDeviceHelper.GetGamepadSlotStatus(3)));
        }

        private static void AddPlayerAssignmentLine(TextMenuExt.SubMenu subMenu, string label, PlayerControlProfile profile)
        {
            subMenu.Add(new TextMenu.SubHeader($"  {label}: {profile.GetAssignmentLabel()}"));
        }

        public Player1ControlSettings Player1 { get; set; } = new();
        public Player2ControlSettings Player2 { get; set; } = new();
        public Player3ControlSettings Player3 { get; set; } = new();
        public Player4ControlSettings Player4 { get; set; } = new();
        public Player5ControlSettings Player5 { get; set; } = new();
        public Player6ControlSettings Player6 { get; set; } = new();
    }
}
