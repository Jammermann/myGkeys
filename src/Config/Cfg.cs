// myGkeys - https://github.com/Jammermann/myGkeys - MIT License (see LICENSE)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace myGkeys
{
    // ------------------------------------------------------------------
    // Configuration line helpers (shared by the app and the editor)
    // ------------------------------------------------------------------
    static class Cfg
    {
        public const int MOD_CTRL = 1, MOD_ALT = 2, MOD_SHIFT = 4, MOD_WIN = 8;

        public static bool SplitLine(string line, out string left, out string kind, out string arg)
        {
            left = null; kind = null; arg = null;
            int eq = line.IndexOf('=');
            if (eq < 0) return false;
            int colon = line.IndexOf(':', eq + 1);
            if (colon < 0) return false;
            left = line.Substring(0, eq).Trim();
            kind = line.Substring(eq + 1, colon - eq - 1).Trim().ToLowerInvariant();
            arg = line.Substring(colon + 1).Trim();
            return true;
        }

        // returns "text", "run", "shortcut" or null
        public static string NormKind(string kind)
        {
            switch (kind)
            {
                case "text": case "tekst": return "text";
                case "run": case "kjør": case "kjor": return "run";
                case "shortcut": case "snarvei": return "shortcut";
                case "mode": return "mode";
                case "macro": return "macro";
            }
            return null;
        }

        // "Shift+M2+G1" -> mods = shift, mode = 2, keyToken = "G1".  mode 0 = any mode.
        public static bool ParseTrigger(string left, out int mods, out int mode, out string keyToken)
        {
            mods = 0; mode = 0; keyToken = null;
            string[] parts = left.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                string pl = p.ToLowerInvariant();
                if (i < parts.Length - 1)
                {
                    if (pl == "ctrl" || pl == "control") mods |= MOD_CTRL;
                    else if (pl == "alt") mods |= MOD_ALT;
                    else if (pl == "shift") mods |= MOD_SHIFT;
                    else if (pl == "win" || pl == "windows") mods |= MOD_WIN;
                    else if (pl == "m1") mode = 1;
                    else if (pl == "m2") mode = 2;
                    else if (pl == "m3") mode = 3;
                    else return false;
                }
                else keyToken = p;
            }
            return !string.IsNullOrEmpty(keyToken);
        }

        public static int GNumber(string token)
        {
            token = token.Trim();
            if (token.Length < 2 || (token[0] != 'G' && token[0] != 'g')) return -1;
            int n;
            if (int.TryParse(token.Substring(1), out n) && n >= 1 && n <= 99) return n;
            return -1;
        }

        public static string DefaultConfig()
        {
            string[] lines = new string[] {
                "# myGkeys configuration. You normally edit this with 'Edit keys...' in the tray menu.",
                "#",
                "# Format, one line per key:   [modifier+][mode+]KEY = type: value",
                "#   type:       text (types the text, \\n = new line), run (program, file, web page, command),",
                "#               shortcut (key combination such as ctrl+c, win+d, MediaPlayPause),",
                "#               mode (switch mode: 1, 2, 3 or next)",
                "#   KEY:        G1..G18 (after 'Calibrate G-keys...'), a key name such as F13, or a key code such as vk124",
                "#   mode:       M1, M2 or M3. Without a mode the line is used in every mode that has no own entry.",
                "#   modifiers:  ctrl, alt, shift, win",
                "",
                "M1+G1 = text: Hello from mode M1!",
                "M2+G1 = text: Hello from mode M2!",
                "M3+G1 = text: Hello from mode M3!",
                "G3 = run: notepad.exe",
                "G4 = run: calc.exe",
                "G5 = run: https://www.google.com",
                "G6 = shortcut: ctrl+c",
                "G7 = shortcut: MediaPlayPause",
                ""
            };
            return string.Join("\r\n", lines);
        }
    }
}
