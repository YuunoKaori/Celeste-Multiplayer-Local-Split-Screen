using System;
using Celeste.Mod;

namespace Celeste.Mod.CelesteMultiplayer
{
    public class CelesteMultiplayerModule : EverestModule
    {
        public static CelesteMultiplayerModule Instance { get; private set; } = null!;

        public override Type SettingsType => typeof(CelesteMultiplayerSettings);
        public static CelesteMultiplayerSettings Settings => (CelesteMultiplayerSettings)Instance._Settings;

        public CelesteMultiplayerModule()
        {
            Instance = this;
        }

        public override void Load()
        {
            MultiplayerInput.Load();
            PlayerSpawning.Load();
            MultiplayerRenderer.Load();
        }

        public override void Unload()
        {
            MultiplayerInput.Unload();
            PlayerSpawning.Unload();
            MultiplayerRenderer.Unload();
        }

        public override void OnInputInitialize()
        {
            base.OnInputInitialize();
            MultiplayerInput.ReloadInputOverrides();
        }
    }

    public enum MultiplayerDeathMode
    {
        AllMustDie,
        OneDeathRestarts
    }

    [SettingName("Celeste Multiplayer")]
    public class CelesteMultiplayerSettings : EverestModuleSettings
    {
        [SettingRange(1, 6)]
        [SettingName("Numero de jugadores")]
        public int PlayerCount { get; set; } = 2;

        [SettingName("Pantalla dividida")]
        public bool SplitScreen { get; set; } = true;

        [SettingName("Modo de muerte")]
        public MultiplayerDeathMode DeathMode { get; set; } = MultiplayerDeathMode.AllMustDie;

        public ControlsSettings Controls { get; set; } = new();

        public DashColorSettings DashColors { get; set; } = new();

        public HairColorSettings HairColors { get; set; } = new();

        public PlayerControlProfile GetPlayerProfile(int playerIndex)
        {
            return playerIndex switch
            {
                0 => Controls.Player1,
                1 => Controls.Player2,
                2 => Controls.Player3,
                3 => Controls.Player4,
                4 => Controls.Player5,
                5 => Controls.Player6,
                _ => Controls.Player1,
            };
        }
    }
}
