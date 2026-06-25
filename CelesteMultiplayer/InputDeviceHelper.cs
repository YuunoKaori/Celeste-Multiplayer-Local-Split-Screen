using System;
using System.Collections.Generic;
using System.Reflection;
using Monocle;

namespace Celeste.Mod.CelesteMultiplayer
{
    public static class InputDeviceHelper
    {
        public static bool IsGamepadConnected(int index)
        {
            try
            {
                if (MInput.GamePads == null || index < 0 || index >= MInput.GamePads.Length)
                    return false;
                return MInput.GamePads[index].Attached;
            }
            catch
            {
                return false;
            }
        }

        public static string GetGamepadDisplayName(int index)
        {
            if (index < 0 || index > 3)
                return $"Mando {index + 1}";

            if (!IsGamepadConnected(index))
                return $"Mando {index + 1} (desconectado)";

            string name = TryGetDeviceName(index);
            if (string.IsNullOrWhiteSpace(name))
                return $"Mando {index + 1} (conectado)";

            return $"Mando {index + 1}: {name}";
        }

        public static List<string> GetGamepadOptionLabels()
        {
            return new List<string>
            {
                "Solo teclado",
                GetGamepadDisplayName(0),
                GetGamepadDisplayName(1),
                GetGamepadDisplayName(2),
                GetGamepadDisplayName(3),
            };
        }

        public static string GetConnectedSummary()
        {
            var connected = new List<string>();
            for (int i = 0; i < 4; i++)
            {
                if (IsGamepadConnected(i))
                    connected.Add(GetGamepadDisplayName(i));
            }

            if (connected.Count == 0)
                return "Mandos detectados: ninguno (solo teclado)";

            return "Mandos detectados: " + string.Join(" | ", connected);
        }

        public static string GetGamepadSlotStatus(int index)
        {
            if (index < 0 || index > 3)
                return $"Mando {index + 1}: desconocido";

            if (!IsGamepadConnected(index))
                return $"Mando {index + 1}: desconectado";

            string name = TryGetDeviceName(index);
            if (string.IsNullOrWhiteSpace(name))
                return $"Mando {index + 1}: conectado";

            return $"Mando {index + 1}: {name}";
        }

        private static string TryGetDeviceName(int index)
        {
            try
            {
                if (MInput.GamePads == null || index >= MInput.GamePads.Length)
                    return "";

                object pad = MInput.GamePads[index];
                if (pad == null)
                    return "";

                foreach (string member in new[] { "Name", "DeviceName", "DisplayName" })
                {
                    PropertyInfo prop = pad.GetType().GetProperty(member, BindingFlags.Public | BindingFlags.Instance);
                    if (prop?.GetValue(pad) is string value && !string.IsNullOrWhiteSpace(value))
                        return value.Trim();
                }
            }
            catch
            {
            }

            return "";
        }
    }
}
