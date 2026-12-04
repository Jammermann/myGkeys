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
        // ---------------- Diagnostics: debug log and About ----------------
        // The debug log is OFF until it is switched on in the tray menu. It never contains typed text or the
        // identity of normal keys: only what the program receives from the keyboard's G/M/MR interface,
        // power notifications (display on/off, suspend/resume), and whether *any* keyboard input happened
        // while the display was off. Written to %APPDATA%\myGkeys\debug.log (max ~256 KB, then rotated).

        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        ToolStripMenuItem debugItem;
        bool debugOn = false;
        string debugLogPath;
        readonly object debugLock = new object();

        void InitDiagnostics()
        {
            debugLogPath = Path.Combine(Path.GetDirectoryName(configPath), "debug.log");
        }

        // Milliseconds since the last keyboard/mouse input in this Windows session (-1 if unknown).
        // A large value when the display switches on means that no input caused it.
        static long IdleMs()
        {
            LASTINPUTINFO li = new LASTINPUTINFO();
            li.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref li)) return -1;
            uint now = unchecked((uint)Environment.TickCount);
            return unchecked(now - li.dwTime);
        }

        void SetDebug(bool on)
        {
            if (!on)
            {
                DebugLog("==== debug log stopped ====");
                debugOn = false;
                return;
            }
            debugOn = true;
            DebugLog("==== debug log started: myGkeys " + AboutForm.VersionText() +
                ", Windows " + Environment.OSVersion.Version +
                ", display " + (displayOff ? "off" : "on") +
                ", power notification: " + powerStatus +
                ", calibrated device: " + (gDevice ?? "(none)") +
                ", mode M" + mode + " ====");
        }

        void DebugLog(string text)
        {
            if (!debugOn) return;
            try
            {
                lock (debugLock)
                {
                    FileInfo fi = new FileInfo(debugLogPath);
                    if (fi.Exists && fi.Length > 262144)
                    {
                        string old = Path.Combine(fi.DirectoryName, "debug.old.log");
                        if (File.Exists(old)) File.Delete(old);
                        fi.MoveTo(old);
                    }
                    File.AppendAllText(debugLogPath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + text + "\r\n",
                        Encoding.UTF8);
                }
            }
            catch { }
        }

        void ShowAbout()
        {
            using (AboutForm f = new AboutForm(Path.GetDirectoryName(configPath))) f.ShowDialog();
        }
    }
}
