using System;
using Celeste;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    internal static class PlayerColorSettingsHelper
    {
        public static int[] CreateDefaultIndices(Func<int, int> defaultForPlayer)
        {
            int[] indices = new int[6];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = defaultForPlayer(i);
            return indices;
        }

        public static void PopulateColorMenu(
            TextMenuExt.SubMenu subMenu,
            string header,
            int[] indices,
            Func<int, int> defaultForPlayer,
            Action refresh)
        {
            subMenu.Add(new TextMenu.SubHeader(header));
            subMenu.Add(new TextMenu.SubHeader("Si repites un color, se intercambia con el otro jugador."));

            int max = PlayerColorPalette.Colors.Count - 1;
            for (int slot = 0; slot < 6; slot++)
            {
                int selected = GetColorIndex(indices, defaultForPlayer, slot);
                subMenu.Add(new TextMenu.Slider(
                    $"Jugador {slot + 1}",
                    i => PlayerColorPalette.GetName(i),
                    selected,
                    0,
                    max)
                    .Change(i =>
                    {
                        AssignUniqueColor(indices, slot, i, defaultForPlayer);
                        refresh();
                    }));
            }
        }

        public static int ClampColorIndex(int colorIndex, int fallback)
        {
            if (colorIndex < 0 || colorIndex >= PlayerColorPalette.Colors.Count)
                return fallback;
            return colorIndex;
        }

        public static int GetColorIndex(int[] indices, Func<int, int> defaultForPlayer, int playerIndex)
        {
            if (playerIndex < 0 || playerIndex >= indices.Length)
                return defaultForPlayer(0);

            return ClampColorIndex(indices[playerIndex], defaultForPlayer(playerIndex));
        }

        public static void AssignUniqueColor(int[] indices, int playerSlot, int newColorIndex, Func<int, int> defaultForPlayer)
        {
            newColorIndex = ClampColorIndex(newColorIndex, defaultForPlayer(playerSlot));

            int current = GetColorIndex(indices, defaultForPlayer, playerSlot);
            if (current == newColorIndex)
                return;

            for (int i = 0; i < indices.Length; i++)
            {
                if (i == playerSlot)
                    continue;
                if (GetColorIndex(indices, defaultForPlayer, i) == newColorIndex)
                    indices[i] = current;
            }

            indices[playerSlot] = newColorIndex;
        }
    }
}
