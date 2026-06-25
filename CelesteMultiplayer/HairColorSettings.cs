using System;
using Celeste;
using Celeste.Mod;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    [SettingSubMenu]
    [SettingName("Colores de cabello")]
    public class HairColorSettings
    {
        [SettingIgnore]
        public int[] Indices { get; set; } = PlayerColorSettingsHelper.CreateDefaultIndices(PlayerColorPalette.HairDefaultForPlayer);

        [SettingName("Ajustar colores")]
        public bool Setup { get; set; } = true;

        public void CreateSetupEntry(TextMenuExt.SubMenu subMenu, bool inGame)
        {
            PlayerColorSettingsHelper.PopulateColorMenu(
                subMenu,
                "Color del cabello por jugador",
                Indices,
                PlayerColorPalette.HairDefaultForPlayer,
                PlayerSpawning.RefreshAllPlayerVisuals);
        }

        public int GetColorIndex(int playerIndex)
        {
            return PlayerColorSettingsHelper.GetColorIndex(
                Indices,
                PlayerColorPalette.HairDefaultForPlayer,
                playerIndex);
        }
    }
}
