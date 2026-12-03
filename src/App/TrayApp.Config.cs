// MyGKeys - https://github.com/Jammermann/MyGKeys - MIT License (see LICENSE)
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

namespace MyGKeys
{
    partial class TrayApp
    {
        // ---------------- Configuration ----------------
        void OpenConfig()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("notepad.exe", "\"" + configPath + "\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex) { Tip(ex.Message); }
        }

        void ShowEditor()
        {
            if (editorForm != null && !editorForm.IsDisposed)
            {
                editorForm.Activate();
                return;
            }
            editorForm = new EditorForm(configPath, mode, delegate { LoadConfig(true); });
            editorForm.Show();
        }

        void LoadGKeys()
        {
            gMap.Clear();
            gNoise.Clear();
            modeIds.Clear();
            mrId = null;
            gDevice = null;
            if (!File.Exists(gkeysPath)) return;
            try
            {
                foreach (string raw in File.ReadAllLines(gkeysPath, Encoding.UTF8))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim();
                    string v = raw.Substring(eq + 1).Trim().ToUpperInvariant();
                    if (k.ToLowerInvariant() == "device") gDevice = v;
                    else if (k.ToLowerInvariant() == "noise")
                    {
                        foreach (string nb in v.Split(',')) if (nb.Trim().Length > 0) gNoise.Add(nb.Trim());
                    }
                    else gMap[k] = v;
                }
            }
            catch { }
            for (int m = 1; m <= 3; m++)
            {
                string id;
                if (gMap.TryGetValue("M" + m, out id)) modeIds[id] = m;
            }
            string mid;
            if (gMap.TryGetValue("MR", out mid)) mrId = mid;
        }

        static long VkKey(int mode, int mods, int vk) { return ((long)(mode * 16 + mods)) * 256 + vk; }

        bool LookupVk(int mods, int vk, out Action act)
        {
            return vkMap.TryGetValue(VkKey(mode, mods, vk), out act) || vkMap.TryGetValue(VkKey(0, mods, vk), out act);
        }

        bool LookupDev(int mods, string id, out Action act)
        {
            return devMap.TryGetValue(mode + "|" + mods + "|" + id, out act) || devMap.TryGetValue("0|" + mods + "|" + id, out act);
        }

        void LoadConfig(bool report)
        {
            vkMap.Clear();
            devMap.Clear();
            LoadGKeys();
            int ok = 0, bad = 0, pending = 0;
            string firstBad = null;
            string[] lines;
            try { lines = File.ReadAllLines(configPath, Encoding.UTF8); }
            catch (Exception ex) { Tip(string.Format(Loc.T("tip.readfail"), ex.Message)); return; }

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;

                string left, kindRaw, arg;
                int mods, lineMode;
                string keyToken;
                if (!Cfg.SplitLine(line, out left, out kindRaw, out arg) || !Cfg.ParseTrigger(left, out mods, out lineMode, out keyToken))
                { bad++; if (firstBad == null) firstBad = line; continue; }

                string kind = Cfg.NormKind(kindRaw);
                Action act = null;
                string a = arg;
                if (kind == "text")
                {
                    string t = a.Replace("\\n", "\n");
                    act = delegate { TypeText(t); };
                }
                else if (kind == "run") act = delegate { RunCommand(a); };
                else if (kind == "shortcut") act = delegate { PressShortcut(a); };
                else if (kind == "macro") act = delegate { PlayMacro(a); };
                else if (kind == "mode")
                {
                    string mv = a.Trim().ToLowerInvariant().TrimStart('m');
                    int target = -1;
                    if (mv == "next") target = 0;
                    else
                    {
                        int tm;
                        if (int.TryParse(mv, out tm) && tm >= 1 && tm <= 3) target = tm;
                    }
                    if (target >= 0) act = delegate { RequestMode(target); };
                }
                if (act == null) { bad++; if (firstBad == null) firstBad = line; continue; }

                string upper = keyToken.ToUpperInvariant();
                if (Cfg.GNumber(keyToken) > 0)
                {
                    string id;
                    if (gMap.TryGetValue("G" + Cfg.GNumber(keyToken), out id)) { devMap[lineMode + "|" + mods + "|" + id] = act; ok++; }
                    else pending++;
                }
                else if (upper.StartsWith("HID") || upper.StartsWith("RAWKEY"))
                {
                    devMap[lineMode + "|" + mods + "|" + upper] = act;
                    ok++;
                }
                else
                {
                    int vk = ParseKey(keyToken);
                    if (vk < 0) { bad++; if (firstBad == null) firstBad = line; continue; }
                    vkMap[VkKey(lineMode, mods, vk)] = act;
                    ok++;
                }
            }

            if (bad > 0) Tip(string.Format(Loc.T("tip.loadedbad"), ok, bad, firstBad));
            else if (pending > 0 && gMap.Count == 0) Tip(Loc.T("tip.notcal"));
            else if (report) Tip(string.Format(Loc.T("tip.loaded"), ok));
        }

        static int ParseKey(string name)
        {
            name = name.Trim();
            if (name.Length == 0) return -1;
            string low = name.ToLowerInvariant();
            if (low.StartsWith("vk"))
            {
                int n;
                if (int.TryParse(low.Substring(2), out n) && n > 0 && n < 256) return n;
            }
            switch (low)
            {
                case "enter": name = "Return"; break;
                case "esc": name = "Escape"; break;
                case "del": name = "Delete"; break;
                case "ins": name = "Insert"; break;
                case "pgup": name = "PageUp"; break;
                case "pgdn": name = "PageDown"; break;
                case "win": name = "LWin"; break;
                case "ctrl": name = "ControlKey"; break;
                case "alt": name = "Menu"; break;
                case "shift": name = "ShiftKey"; break;
                case "play": name = "MediaPlayPause"; break;
            }
            if (name.Length == 1 && char.IsDigit(name[0])) name = "D" + name;
            try
            {
                object o = Enum.Parse(typeof(Keys), name, true);
                int v = ((int)(Keys)o) & 0xFF;
                return v == 0 ? -1 : v;
            }
            catch { return -1; }
        }
    }
}
