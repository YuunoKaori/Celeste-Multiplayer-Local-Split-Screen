using System;
using Celeste;
using Celeste.Mod;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    [SettingSubMenu]
    [SettingName("Colores de dash")]
    public class DashColorSettings
    {
        [SettingIgnore]
        public int[] Indices { get; set; } = PlayerColorSettingsHelper.CreateDefaultIndices(PlayerColorPalette.DashDefaultForPlayer);

        [SettingName("Ajustar colores")]
        public bool Setup { get; set; } = true;

        public void CreateSetupEntry(TextMenuExt.SubMenu subMenu, bool inGame)
        {
            PlayerColorSettingsHelper.PopulateColorMenu(
                subMenu,
                "Color del dash por jugador",
                Indices,
                PlayerColorPalette.DashDefaultForPlayer,
                PlayerSpawning.RefreshAllPlayerVisuals);
        }

        public int GetColorIndex(int playerIndex)
        {
            return PlayerColorSettingsHelper.GetColorIndex(
                Indices,
                PlayerColorPalette.DashDefaultForPlayer,
                playerIndex);
        }
    }
}
