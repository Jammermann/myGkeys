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
        // ---------------- Switching off the F1-F12 emulation of the G-keys ----------------
        // Out of the box the G-keys of this keyboard family also send ordinary keystrokes: G1-G12 send F1-F12
        // and G13-G18 send 1-6. The keyboard stops doing that when it is told to, with one HID output report:
        // report ID 2 followed by 18 zero bytes. Logitech's software did this when it started, and so does the
        // Linux driver hid-lg-g15 for the G15 (the G11 is the same design without the LCD).
        // Without this command, pressing G7 in a web browser starts "caret browsing" (F7), and so on.

        string fkeyStatus = "(not tried)";
        DateTime lastFKeyFix = DateTime.MinValue;
        bool fkeyFailTipShown = false;
        readonly HashSet<string> gKeyDevices = new HashSet<string>(); // e.g. VID_046D&PID_C225

        // True if the signal comes from the G-key interface (usage page 0xFF00, usage 0). The device that was
        // saved by the calibration is only used when no such interface is found.
        bool FromGKeyDevice(DevInfo dev)
        {
            if (dev == null) return true;
            if (gKeyDevices.Count > 0)
            {
                string dk = DeviceKey(dev);
                return dk != null && gKeyDevices.Contains(dk);
            }
            return string.IsNullOrEmpty(gDevice) || dev.Name.ToUpperInvariant().IndexOf(gDevice) >= 0;
        }

        // The calibration once stored the wrong device (for example the mouse receiver) if one of its reports
        // arrived first; every G-key signal was then ignored. With exactly one G-key interface it is corrected.
        void CorrectSavedDevice()
        {
            if (gKeyDevices.Count != 1) return;
            string only = null;
            foreach (string k in gKeyDevices) only = k;
            if (only == null || string.Equals(gDevice, only, StringComparison.OrdinalIgnoreCase)) return;
            DebugLog("saved device '" + (gDevice ?? "(none)") + "' corrected to '" + only + "'");
            gDevice = only;
            if (gMap.Count > 0) SaveGKeys();
        }

        void DisableFKeyEmulation(string reason, bool force)
        {
            if (!force && (DateTime.UtcNow - lastFKeyFix).TotalSeconds < 5) return; // do not repeat all the time
            if (displayOff) return;                                                // never talk to the keyboard with the display off

            List<string> paths = new List<string>();
            foreach (DevInfo d in LogitechDevices())
                if (d.Type == 2 && d.Page == 0xFF00 && d.Usage == 0) paths.Add(d.Name);
            if (paths.Count == 0)
            {
                fkeyStatus = "no G-key interface found";
                DebugLog("F-KEY: " + fkeyStatus + " (" + reason + ")");
                if (force) Tip(string.Format(Loc.T("tip.fkeys.fail"), fkeyStatus));
                return;
            }

            lastFKeyFix = DateTime.UtcNow;
            DebugLog("F-KEY: sending the command that stops F1-F12 emulation (" + reason + ")");
            int delayMs = reason == "startup" ? 1500 : 0; // let Windows start reading from the keyboard first
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (delayMs > 0) Thread.Sleep(delayMs);
                string result = "failed";
                for (int attempt = 1; attempt <= 4 && !result.StartsWith("ok"); attempt++)
                {
                    foreach (string p in paths)
                    {
                        result = TrySendGKeyMode(p);
                        if (result.StartsWith("ok")) break;
                    }
                    if (!result.StartsWith("ok")) Thread.Sleep(250); // the keyboard can ignore the first try
                }
                if (result.StartsWith("ok"))
                {
                    // the keyboard may ignore the first report: send it once more (it does no harm)
                    Thread.Sleep(300);
                    foreach (string p in paths) TrySendGKeyMode(p);
                }
                fkeyStatus = result;
                Log("F-KEY  (" + reason + ") -> " + result);
                DebugLog("F-KEY: " + result);

                bool ok = result.StartsWith("ok");
                if (force) Tip(ok ? Loc.T("tip.fkeys.ok") : string.Format(Loc.T("tip.fkeys.fail"), result));
                else if (!ok && !fkeyFailTipShown)
                {
                    fkeyFailTipShown = true;
                    Tip(string.Format(Loc.T("tip.fkeys.fail"), result));
                }
            });
        }

        // Sends output report 2 (18 zero bytes) to the G-key interface (usage page 0xFF00, usage 0).
        static string TrySendGKeyMode(string path)
        {
            IntPtr h = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return "could not open, error " + Marshal.GetLastWin32Error();
            try
            {
                int inLen = 0, outLen = 0;
                IntPtr pre;
                if (HidD_GetPreparsedData(h, out pre))
                {
                    IntPtr caps = Marshal.AllocHGlobal(128);
                    try
                    {
                        if (HidP_GetCaps(pre, caps) == 0x00110000)
                        {
                            inLen = (ushort)Marshal.ReadInt16(caps, 4);   // InputReportByteLength
                            outLen = (ushort)Marshal.ReadInt16(caps, 6);  // OutputReportByteLength
                        }
                    }
                    finally { Marshal.FreeHGlobal(caps); HidD_FreePreparsedData(pre); }
                }
                // the G-key interface delivers 9-byte input reports (report ID 2 + 8 bytes); skip anything else
                if (inLen != 9) return "skipped: not the G-key interface (input report length " + inLen + ")";

                int len = outLen > 0 ? outLen : 19;
                byte[] data = new byte[len];
                data[0] = 0x02;

                if (HidD_SetOutputReport(h, data, (uint)len)) return "ok (SetOutputReport, " + len + " bytes)";
                string first = "SetOutputReport failed, error " + Marshal.GetLastWin32Error();
                uint written;
                if (WriteFile(h, data, (uint)len, out written, IntPtr.Zero)) return "ok (WriteFile, " + written + " bytes)";
                return first + "; WriteFile failed, error " + Marshal.GetLastWin32Error() + " (output report length " + outLen + ")";
            }
            finally { CloseHandle(h); }
        }
    }
}
