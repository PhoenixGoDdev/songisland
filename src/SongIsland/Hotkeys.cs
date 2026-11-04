using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace SongIsland
{
    /// <summary>Turns "Ctrl+Alt+M" into the values Windows wants, and back.</summary>
    static class Hotkeys
    {
        public static bool TryParse(string spec, out uint mods, out uint vk)
        {
            mods = 0; vk = 0;
            if (string.IsNullOrWhiteSpace(spec)) return false;
            Key key = Key.None;
            foreach (var raw in spec.Split('+'))
            {
                string p = raw.Trim();
                if (p.Length == 0) continue;
                switch (p.ToLowerInvariant())
                {
                    case "ctrl": case "control": mods |= Native.MOD_CONTROL; break;
                    case "alt": mods |= Native.MOD_ALT; break;
                    case "shift": mods |= Native.MOD_SHIFT; break;
                    case "win": case "windows": mods |= Native.MOD_WIN; break;
                    default:
                        string name = p.Length == 1 && char.IsDigit(p[0]) ? "D" + p : p;
                        if (!Enum.TryParse(name, true, out key) || key == Key.None) return false;
                        break;
                }
            }
            if (key == Key.None) return false;
            vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            if (vk == 0) return false;
            return mods != 0 || (key >= Key.F1 && key <= Key.F24);     // a bare letter would break typing
        }

        public static string Format(ModifierKeys m, Key k)
        {
            var parts = new List<string>();
            if (m.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
            if (m.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
            if (m.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
            if (m.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
            string name = k.ToString();
            if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1])) name = name.Substring(1);
            parts.Add(name);
            return string.Join("+", parts);
        }

        public static bool IsModifierKey(Key k) =>
            k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftAlt || k == Key.RightAlt ||
            k == Key.LeftShift || k == Key.RightShift || k == Key.LWin || k == Key.RWin || k == Key.System;
    }
}
