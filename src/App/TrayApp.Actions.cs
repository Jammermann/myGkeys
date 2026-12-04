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
        // ---------------- Actions ----------------
        static void WaitForModifiersRelease()
        {
            for (int i = 0; i < 100 && CurrentMods() != 0; i++) Thread.Sleep(20);
        }

        static void SendVk(ushort vk, bool keyUp)
        {
            uint flags = keyUp ? KEYEVENTF_KEYUP : 0;
            if (vk == 0x21 || vk == 0x22 || vk == 0x23 || vk == 0x24 || (vk >= 0x25 && vk <= 0x28) ||
                vk == 0x2D || vk == 0x2E || vk == 0x5B || vk == 0x5C)
                flags |= KEYEVENTF_EXTENDEDKEY;
            INPUT[] inp = new INPUT[1];
            inp[0].type = 1;
            inp[0].U.ki.wVk = vk;
            inp[0].U.ki.dwFlags = flags;
            SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
        }

        static void SendUnicode(char c)
        {
            INPUT[] inp = new INPUT[2];
            inp[0].type = 1;
            inp[0].U.ki.wScan = c;
            inp[0].U.ki.dwFlags = KEYEVENTF_UNICODE;
            inp[1].type = 1;
            inp[1].U.ki.wScan = c;
            inp[1].U.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
            SendInput(2, inp, Marshal.SizeOf(typeof(INPUT)));
        }

        static void TypeText(string text)
        {
            WaitForModifiersRelease();
            foreach (char c in text)
            {
                if (c == '\r') continue;
                if (c == '\n') { SendVk(0x0D, false); SendVk(0x0D, true); }
                else if (c == '\t') { SendVk(0x09, false); SendVk(0x09, true); }
                else SendUnicode(c);
                Thread.Sleep(2);
            }
        }

        static void PressShortcut(string combo)
        {
            WaitForModifiersRelease();
            List<ushort> mods = new List<ushort>();
            int key = -1;
            string[] parts = combo.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim().ToLowerInvariant();
                if (i < parts.Length - 1)
                {
                    if (p == "ctrl" || p == "control") mods.Add(0x11);
                    else if (p == "alt") mods.Add(0x12);
                    else if (p == "shift") mods.Add(0x10);
                    else if (p == "win" || p == "windows") mods.Add(0x5B);
                }
                else key = ParseKey(parts[i]);
            }
            if (key < 0) throw new Exception("Unknown key in shortcut: " + combo);
            foreach (ushort m in mods) SendVk(m, false);
            SendVk((ushort)key, false);
            Thread.Sleep(10);
            SendVk((ushort)key, true);
            for (int i = mods.Count - 1; i >= 0; i--) SendVk(mods[i], true);
        }

        // "+LShiftKey +H -H -LShiftKey w200 +E -E": + = key down, - = key up, wNNN = wait NNN ms
        static void PlayMacro(string seq)
        {
            WaitForModifiersRelease();
            foreach (string tok in seq.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (tok[0] == '+' || tok[0] == '-')
                {
                    int vk = ParseKey(tok.Substring(1));
                    if (vk > 0) SendVk((ushort)vk, tok[0] == '-');
                    Thread.Sleep(8);
                }
                else if (tok[0] == 'w' || tok[0] == 'W')
                {
                    int ms;
                    if (int.TryParse(tok.Substring(1), out ms)) Thread.Sleep(Math.Max(0, Math.Min(ms, 60000)));
                }
            }
        }

        static void RunCommand(string cmd)
        {
            string file, args = "";
            cmd = cmd.Trim();
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                if (end < 0) { file = cmd.Trim('"'); }
                else { file = cmd.Substring(1, end - 1); args = cmd.Substring(end + 1).Trim(); }
            }
            else
            {
                int sp = cmd.IndexOf(' ');
                if (sp < 0) file = cmd;
                else { file = cmd.Substring(0, sp); args = cmd.Substring(sp + 1).Trim(); }
            }
            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = true;
            Process.Start(psi);
        }
    }
}
