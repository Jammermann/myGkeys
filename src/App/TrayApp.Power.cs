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
        // ---------------- Power state (display off / suspend) ----------------
        // While the display is off, and for a short time after it (or the computer) wakes up, signals from
        // the G/M/MR keys are ignored. Otherwise a stray report from the keyboard could run an action
        // (typing, a shortcut ...) and that input would switch the display back on.
        // The ignored signals are noted in ignored-events.log so that the cause can be found.

        const int PBT_APMSUSPEND = 0x0004;
        const int PBT_APMRESUMESUSPEND = 0x0007;
        const int PBT_APMRESUMEAUTOMATIC = 0x0012;
        const int PBT_POWERSETTINGCHANGE = 0x8013;
        const int WakeGraceMs = 2000;
        static readonly Guid DisplayStateGuid = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47"); // GUID_CONSOLE_DISPLAY_STATE

        PowerWindow powerWindow;
        IntPtr powerNotify = IntPtr.Zero;
        bool displayOff = false;
        DateTime ignoreUntil = DateTime.MinValue;
        string ignoredLogPath;
        string powerStatus = "(not started)";

        void InitPower()
        {
            ignoredLogPath = Path.Combine(Path.GetDirectoryName(configPath), "ignored-events.log");
            powerWindow = new PowerWindow(OnPowerEvent, OnDevicesChanged);
            Guid g = DisplayStateGuid;
            powerNotify = RegisterPowerSettingNotification(powerWindow.Handle, ref g, 0); // 0 = deliver to a window
            powerStatus = powerNotify != IntPtr.Zero ? "registered" : "FAILED (error " + Marshal.GetLastWin32Error() + ")";
        }

        // A USB device was connected or removed (or the keyboard started up again): wait until things have
        // settled, then make sure the G-keys are not sending F1-F12.
        System.Windows.Forms.Timer devChangeTimer;

        void OnDevicesChanged()
        {
            if (devChangeTimer == null)
            {
                devChangeTimer = new System.Windows.Forms.Timer();
                devChangeTimer.Interval = 1500;
                devChangeTimer.Tick += delegate
                {
                    devChangeTimer.Stop();
                    if (displayOff) return;
                    DebugLog("USB devices changed");
                    RegisterDevices(); // a new device may use other usages on the vendor page: keep them excluded
                    DisableFKeyEmulation("USB devices changed", false);
                };
            }
            devChangeTimer.Stop();
            devChangeTimer.Start();
        }

        void ShutdownPower()
        {
            if (powerNotify != IntPtr.Zero)
            {
                UnregisterPowerSettingNotification(powerNotify);
                powerNotify = IntPtr.Zero;
            }
            if (devChangeTimer != null) devChangeTimer.Stop();
            if (powerWindow != null) powerWindow.DestroyHandle();
        }

        void OnPowerEvent(int what, IntPtr lParam)
        {
            if (what == PBT_POWERSETTINGCHANGE)
            {
                // POWERBROADCAST_SETTING: Guid (16 bytes), DataLength (4 bytes), Data
                byte[] gb = new byte[16];
                Marshal.Copy(lParam, gb, 0, 16);
                if (new Guid(gb) == DisplayStateGuid && Marshal.ReadInt32(lParam, 16) >= 4)
                {
                    int state = Marshal.ReadInt32(lParam, 20); // 0 = off, 1 = on, 2 = dimmed
                    DebugLog("POWER display " + (state == 0 ? "OFF" : (state == 1 ? "ON" : "DIMMED")) + "   (time since last input: " + IdleMs() + " ms)");
                    SetDisplayOff(state == 0);
                }
            }
            else if (what == PBT_APMSUSPEND)
            {
                DebugLog("POWER suspend");
                SetDisplayOff(true);
            }
            else if (what == PBT_APMRESUMEAUTOMATIC || what == PBT_APMRESUMESUSPEND)
            {
                DebugLog("POWER resume   (time since last input: " + IdleMs() + " ms)");
                SetDisplayOff(false);
            }
        }

        void SetDisplayOff(bool off)
        {
            if (displayOff == off) return;
            if (!off) ignoreUntil = DateTime.UtcNow.AddMilliseconds(WakeGraceMs);
            displayOff = off;
            if (off) UnregisterDevices();   // stop reading the keyboards' HID interfaces while the display is off
            else
            {
                RegisterDevices();          // and start again when it is on
                DisableFKeyEmulation("display on", false);
            }
        }

        bool DeviceInputSuppressed()
        {
            return displayOff || DateTime.UtcNow < ignoreUntil;
        }

        void LogIgnored(string id)
        {
            try
            {
                FileInfo fi = new FileInfo(ignoredLogPath);
                if (fi.Exists && fi.Length > 65536) fi.Delete(); // keep the file small
                File.AppendAllText(ignoredLogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  ignored " + id +
                    (displayOff ? "  (display off)" : "  (just after display/system wake)") + "\r\n", Encoding.UTF8);
            }
            catch { }
        }
    }
}
