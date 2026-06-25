using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    internal readonly struct PaletteColor
    {
        public string Name { get; init; }
        public string Hex { get; init; }

        public Color Color => Calc.HexToColor(Hex);
    }

    internal static class PlayerColorPalette
    {
        public static readonly IReadOnlyList<PaletteColor> Colors = new[]
        {
            new PaletteColor { Name = "Rojo", Hex = "ff4444" },
            new PaletteColor { Name = "Verde", Hex = "00cc44" },
            new PaletteColor { Name = "Naranja", Hex = "ff8800" },
            new PaletteColor { Name = "Morado", Hex = "aa44ff" },
            new PaletteColor { Name = "Cyan", Hex = "00ddff" },
            new PaletteColor { Name = "Rosa", Hex = "ff66aa" },
            new PaletteColor { Name = "Amarillo", Hex = "ffee00" },
            new PaletteColor { Name = "Azul", Hex = "4488ff" },
            new PaletteColor { Name = "Lima", Hex = "99ff33" },
            new PaletteColor { Name = "Magenta", Hex = "ff00cc" },
            new PaletteColor { Name = "Turquesa", Hex = "00ccaa" },
            new PaletteColor { Name = "Blanco", Hex = "ffffff" },
        };

        public static int DashDefaultForPlayer(int playerIndex)
        {
            int[] defaults = { 0, 1, 2, 3, 4, 5 };
            return defaults[Calc.Clamp(playerIndex, 0, 5)];
        }

        public static int HairDefaultForPlayer(int playerIndex)
        {
            int[] defaults = { 7, 1, 2, 4, 6, 9 };
            return defaults[Calc.Clamp(playerIndex, 0, 5)];
        }

        public static string GetName(int colorIndex)
        {
            colorIndex = Calc.Clamp(colorIndex, 0, Colors.Count - 1);
            return Colors[colorIndex].Name;
        }

        public static Color GetColor(int colorIndex)
        {
            colorIndex = Calc.Clamp(colorIndex, 0, Colors.Count - 1);
            return Colors[colorIndex].Color;
        }

        public static Color GetDashShade(Color baseColor, int dashes)
        {
            if (dashes <= 0)
                return ScaleColor(baseColor, 0.45f);
            if (dashes >= 2)
                return ScaleColor(baseColor, 1.35f);
            return baseColor;
        }

        public static Color GetPlayerDashColor(int playerIndex, int dashes)
        {
            int colorIndex = CelesteMultiplayerModule.Settings.DashColors.GetColorIndex(playerIndex);
            return GetDashShade(GetColor(colorIndex), dashes);
        }

        public static Color GetPlayerHairColor(int playerIndex)
        {
            int colorIndex = CelesteMultiplayerModule.Settings.HairColors.GetColorIndex(playerIndex);
            return GetColor(colorIndex);
        }

        private static Color ScaleColor(Color color, float factor)
        {
            return new Color(
                (byte)Math.Clamp(color.R * factor, 0, 255),
                (byte)Math.Clamp(color.G * factor, 0, 255),
                (byte)Math.Clamp(color.B * factor, 0, 255),
                color.A);
        }
    }
}
