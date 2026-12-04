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
    partial class TrayApp
    {
        // ---------------- Macro recording (MR key) ----------------
        // MR -> press a G-key -> type keys -> MR.  Saved as "M<mode>+G<n> = macro: +Key -Key ..." in the config file.
        void OnMrPressed()
        {
            if (recState == 0) { recState = 1; UpdateIcon(); Tip(Loc.T("macro.armed")); }
            else if (recState == 1) { recState = 0; UpdateIcon(); Tip(Loc.T("macro.cancel")); }
            else StopRecording();
        }

        int GKeyNumber(string id)
        {
            for (int n = 1; n <= 18; n++)
            {
                string v;
                if (gMap.TryGetValue("G" + n, out v) && v == id) return n;
            }
            return -1;
        }

        void StartRecording(int n)
        {
            recKey = n;
            recMode = mode;
            recEvents.Clear();
            recDown.Clear();
            recState = 2;
            UpdateIcon();
            Tip(string.Format(Loc.T("macro.started"), "G" + n, recMode));
        }

        static string KeyToken(uint vk)
        {
            Keys k = (Keys)vk;
            return Enum.IsDefined(typeof(Keys), k) ? k.ToString() : "vk" + vk;
        }

        void RecordKey(uint vk, bool down, bool up)
        {
            if (down)
            {
                if (recDown.Contains(vk)) return; // auto-repeat
                recDown.Add(vk);
                recEvents.Add("+" + KeyToken(vk));
            }
            else if (up)
            {
                if (recDown.Remove(vk)) recEvents.Add("-" + KeyToken(vk));
            }
        }

        void StopRecording()
        {
            foreach (uint vk in new List<uint>(recDown)) recEvents.Add("-" + KeyToken(vk)); // release anything still held
            recDown.Clear();
            recState = 0;
            UpdateIcon();
            if (recEvents.Count == 0) { Tip(Loc.T("macro.empty")); return; }
            try
            {
                SaveMacro(recMode, recKey, string.Join(" ", recEvents.ToArray()));
                LoadConfig(false);
                if (editorForm != null && !editorForm.IsDisposed) editorForm.Reload();
                Tip(string.Format(Loc.T("macro.saved"), "G" + recKey, recMode, recEvents.Count));
            }
            catch (Exception ex) { Tip(ex.Message); }
        }

        // Replaces any existing line for the same mode+key, keeps everything else in the file untouched.
        void SaveMacro(int m, int n, string seq)
        {
            string trigger = "M" + m + "+G" + n;
            List<string> output = new List<string>();
            string[] lines = File.Exists(configPath) ? File.ReadAllLines(configPath, Encoding.UTF8) : new string[0];
            foreach (string raw in lines)
            {
                string left, kind, arg;
                string t = raw.Trim();
                if (t.Length > 0 && t[0] != '#' && t[0] != ';' && Cfg.SplitLine(t, out left, out kind, out arg) &&
                    string.Equals(left.Replace(" ", ""), trigger, StringComparison.OrdinalIgnoreCase))
                    continue;
                output.Add(raw);
            }
            output.Add(trigger + " = macro: " + seq);
            File.WriteAllLines(configPath, output.ToArray(), new UTF8Encoding(true));
        }
    }
}
