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
        // ---------------- Keyboard hook (normal keys) ----------------
        static int CurrentMods()
        {
            int m = 0;
            if ((GetAsyncKeyState(0x11) & 0x8000) != 0) m |= MOD_CTRL;
            if ((GetAsyncKeyState(0x12) & 0x8000) != 0) m |= MOD_ALT;
            if ((GetAsyncKeyState(0x10) & 0x8000) != 0) m |= MOD_SHIFT;
            if ((GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0) m |= MOD_WIN;
            return m;
        }

        static string ModsText(int m)
        {
            string s = "";
            if ((m & MOD_CTRL) != 0) s += "Ctrl+";
            if ((m & MOD_ALT) != 0) s += "Alt+";
            if ((m & MOD_SHIFT) != 0) s += "Shift+";
            if ((m & MOD_WIN) != 0) s += "Win+";
            return s;
        }

        static bool IsModifierVk(uint vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;
        }

        IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                try
                {
                    KBDLLHOOKSTRUCT k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    bool injected = (k.flags & 0x10) != 0;
                    int msg = wParam.ToInt32();
                    bool down = msg == 0x100 || msg == 0x104;
                    bool up = msg == 0x101 || msg == 0x105;
                    if ((down || up) && DeviceInputSuppressed())
                        DebugLog("KEYBOARD key " + (down ? "down" : "up") + (injected ? " injected by a program" : " from keyboard hardware") + " while display off or just woken");
                    if (down && !injected && displayOff) SetDisplayOff(false);

                    if (!injected && recState == 2)
                    {
                        RecordKey(k.vkCode, down, up);   // macro recording: record and let the key through
                        return CallNextHookEx(hook, nCode, wParam, lParam);
                    }

                    if (!injected)
                    {
                        if (up && swallowed.Contains(k.vkCode))
                        {
                            swallowed.Remove(k.vkCode);
                            return (IntPtr)1;
                        }
                        if (down)
                        {
                            if (swallowed.Contains(k.vkCode)) return (IntPtr)1; // auto-repeat

                            if (learn)
                            {
                                if (!IsModifierVk(k.vkCode))
                                    Log("KEY    " + ModsText(CurrentMods()) + ((Keys)k.vkCode).ToString() + "   (vk" + k.vkCode + ", scan 0x" + k.scanCode.ToString("X2") + ")");
                            }
                            else
                            {
                                Action act;
                                if (LookupVk(CurrentMods(), (int)k.vkCode, out act))
                                {
                                    swallowed.Add(k.vkCode);
                                    RunAsync(act);
                                    return (IntPtr)1;
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            return CallNextHookEx(hook, nCode, wParam, lParam);
        }

        void RunAsync(Action act)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { act(); }
                catch (Exception ex) { Tip(ex.Message); }
            });
        }

        // ---------------- Raw input (G-keys) ----------------
        DevInfo GetDev(IntPtr h)
        {
            DevInfo d;
            if (devCache.TryGetValue(h, out d)) return d;
            d = new DevInfo();

            uint n = 0;
            GetRawInputDeviceInfo(h, RIDI_DEVICENAME, IntPtr.Zero, ref n);
            if (n > 0)
            {
                IntPtr p = Marshal.AllocHGlobal((int)n * 2 + 4);
                try
                {
                    uint n2 = n;
                    if (GetRawInputDeviceInfo(h, RIDI_DEVICENAME, p, ref n2) != uint.MaxValue)
                        d.Name = Marshal.PtrToStringUni(p) ?? "";
                }
                finally { Marshal.FreeHGlobal(p); }
            }
            d.Logitech = d.Name.ToUpperInvariant().Contains("VID_046D");

            IntPtr q = Marshal.AllocHGlobal(64);
            try
            {
                Marshal.WriteInt32(q, 0, 32);
                uint s = 32;
                if (GetRawInputDeviceInfo(h, RIDI_DEVICEINFO, q, ref s) != uint.MaxValue)
                {
                    d.Type = Marshal.ReadInt32(q, 4);
                    if (d.Type == 2)
                    {
                        d.Page = (ushort)Marshal.ReadInt16(q, 8 + 12);
                        d.Usage = (ushort)Marshal.ReadInt16(q, 8 + 14);
                    }
                }
            }
            finally { Marshal.FreeHGlobal(q); }

            devCache[h] = d;
            return d;
        }

        List<DevInfo> LogitechDevices()
        {
            List<DevInfo> result = new List<DevInfo>();
            foreach (DevInfo d in AllRawDevices()) if (d.Logitech) result.Add(d);
            return result;
        }

        List<DevInfo> AllRawDevices()
        {
            List<DevInfo> result = new List<DevInfo>();
            uint count = 0;
            int size = Marshal.SizeOf(typeof(RAWINPUTDEVICELIST));
            GetRawInputDeviceList(null, ref count, (uint)size);
            if (count == 0) return result;
            RAWINPUTDEVICELIST[] list = new RAWINPUTDEVICELIST[count];
            uint got = GetRawInputDeviceList(list, ref count, (uint)size);
            if (got == uint.MaxValue) return result;
            for (int i = 0; i < got; i++)
            {
                result.Add(GetDev(list[i].hDevice));
            }
            return result;
        }

        // the raw-input registrations that are currently active (so they can be removed while the display is off)
        List<RAWINPUTDEVICE> registeredDevices = new List<RAWINPUTDEVICE>();

        void RegisterDevices()
        {
            registeredDevices.Clear();
            gKeyDevices.Clear();
            devCache.Clear();
            prevReports.Clear();
            regLog.Clear();
            uint size = (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE));

            // Registers one usage page / usage. Returns true if Windows accepted it.
            Func<int, int, uint, bool, bool> reg = delegate(int page, int usage, uint flags, bool withWindow)
            {
                RAWINPUTDEVICE[] r = new RAWINPUTDEVICE[1];
                r[0].usUsagePage = (ushort)page;
                r[0].usUsage = (ushort)usage;
                r[0].dwFlags = flags;
                r[0].hwndTarget = withWindow ? rawWindow.Handle : IntPtr.Zero;
                bool ok = RegisterRawInputDevices(r, 1, size);
                regLog.Add("Register page 0x" + page.ToString("X4") + " usage 0x" + usage.ToString("X2") +
                    ((flags & RIDEV_EXCLUDE) != 0 ? " (exclude)" : "") +
                    (ok ? ": ok" : ": FAILED, error " + Marshal.GetLastWin32Error()));
                if (ok) registeredDevices.Add(r[0]);
                return ok;
            };

            List<DevInfo> all = AllRawDevices();
            foreach (DevInfo d in all)
            {
                if (d.Logitech && d.Type == 2 && d.Page == 0xFF00 && d.Usage == 0)
                {
                    string gk = DeviceKey(d);
                    if (gk != null) gKeyDevices.Add(gk); // the interface that sends G/M/MR keys
                }
            }

            reg(1, 6, RIDEV_INPUTSINK, true); // keyboards (keystrokes without a key code, diagnostics)

            if (gKeyDevices.Count > 0)
            {
                // The G-key interface has usage 0, which can only be registered as "the whole usage page".
                // Windows counts every report that arrives through a registration as user input, which resets
                // the idle timer: it can switch the display on and keep it from ever going to sleep. Other devices
                // use other usages on the same page (the mouse receiver, the media keys of the keyboard ...), so
                // those usages are excluded and never read by this program.
                if (reg(0xFF00, 0, RIDEV_INPUTSINK | RIDEV_PAGEONLY, true))
                {
                    HashSet<int> excluded = new HashSet<int>();
                    foreach (DevInfo d in all)
                    {
                        if (d.Type != 2 || d.Page != 0xFF00 || d.Usage == 0 || !excluded.Add(d.Usage)) continue;
                        if (!reg(0xFF00, d.Usage, RIDEV_EXCLUDE, false)) reg(0xFF00, d.Usage, RIDEV_EXCLUDE, true);
                    }
                }
            }
            CorrectSavedDevice();
            DebugLog("RAW INPUT registered for " + registeredDevices.Count + " entries (" + string.Join("; ", regLog.ToArray()) + ")");
        }

        // While the display is off the program must not read from the keyboards' HID interfaces at all:
        // Windows can treat a report on a registered interface as input, and that input switches the display on.
        void UnregisterDevices()
        {
            int removed = 0, total = 0;
            for (int i = registeredDevices.Count - 1; i >= 0; i--)
            {
                RAWINPUTDEVICE d = registeredDevices[i];
                // An exclusion cannot be removed (Windows answers error 1004, invalid flags). It does nothing
                // without the page registration, which is removed below, and it is registered again together with it.
                if ((d.dwFlags & RIDEV_EXCLUDE) != 0) continue;
                total++;
                RAWINPUTDEVICE[] r = new RAWINPUTDEVICE[1];
                r[0].usUsagePage = d.usUsagePage;
                r[0].usUsage = d.usUsage;
                r[0].dwFlags = RIDEV_REMOVE | (d.dwFlags & (RIDEV_PAGEONLY | RIDEV_EXCLUDE));
                r[0].hwndTarget = IntPtr.Zero; // must be NULL when removing
                if (RegisterRawInputDevices(r, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)))) removed++;
                else DebugLog("RAW INPUT could not remove page 0x" + d.usUsagePage.ToString("X4") + " usage 0x" + d.usUsage.ToString("X2") + ", error " + Marshal.GetLastWin32Error());
            }
            DebugLog("RAW INPUT registrations removed: " + removed + " of " + total + " (display off; exclusions stay but have no effect without the page registration)");
            registeredDevices.Clear();
        }

        void OnRawInput(IntPtr hRaw)
        {
            uint hs = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));
            uint size = 0;
            if (GetRawInputData(hRaw, RID_INPUT, IntPtr.Zero, ref size, hs) != 0 || size == 0) return;
            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                if (GetRawInputData(hRaw, RID_INPUT, buf, ref size, hs) == uint.MaxValue) return;
                RAWINPUTHEADER h = (RAWINPUTHEADER)Marshal.PtrToStructure(buf, typeof(RAWINPUTHEADER));
                int hdr = (int)hs;
                DevInfo dev = GetDev(h.hDevice);
                if (displayOff) DebugLog("RAW INPUT while display off: " + dev.Describe());
                if (!dev.Logitech) return;

                if (h.dwType == 2) // HID
                {
                    int sizeHid = Marshal.ReadInt32(buf, hdr);
                    int count = Marshal.ReadInt32(buf, hdr + 4);
                    if (sizeHid <= 0 || count <= 0) return;
                    for (int i = 0; i < count; i++)
                    {
                        byte[] rep = new byte[sizeHid];
                        Marshal.Copy(new IntPtr(buf.ToInt64() + hdr + 8 + i * sizeHid), rep, 0, sizeHid);
                        HandleReport(dev, h.hDevice, rep);
                    }
                }
                else if (h.dwType == 1) // keyboard
                {
                    int make = (ushort)Marshal.ReadInt16(buf, hdr);
                    int flags = (ushort)Marshal.ReadInt16(buf, hdr + 2);
                    int vkey = (ushort)Marshal.ReadInt16(buf, hdr + 6);
                    bool brk = (flags & 1) != 0;
                    if (learn) Log("RAWKEY " + (brk ? "up   " : "down ") + "scan 0x" + make.ToString("X2") + ", vkey " + vkey);
                    if (!brk && gKeyDevices.Count > 0)
                    {
                        // a keystroke from the G-key device itself means the F1-F12 emulation is switched on
                        string dk = DeviceKey(dev);
                        if (dk != null && gKeyDevices.Contains(dk)) DisableFKeyEmulation("a G-key sent a keystroke", false);
                    }
                    if (!brk && (vkey == 0xFF || vkey == 0)) HandleDeviceEvent("RAWKEY:" + make.ToString("X2"), dev);
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        void HandleReport(DevInfo dev, IntPtr hDevice, byte[] rep)
        {
            string stateKey = hDevice.ToInt64() + ":" + rep[0];
            byte[] old;
            if (!prevReports.TryGetValue(stateKey, out old) || old.Length != rep.Length) old = new byte[rep.Length];
            prevReports[stateKey] = rep;

            // every bit that went from 0 to 1 is a "pressed" event: HID<reportId>:<byte>.<bit>
            List<string> rising = new List<string>();
            for (int i = 1; i < rep.Length; i++)
            {
                int r = rep[i] & ~old[i];
                for (int b = 0; b < 8; b++)
                    if (((r >> b) & 1) != 0) rising.Add("HID" + rep[0] + ":" + i + "." + b);
            }

            if (learn)
            {
                bool anySet = false;
                for (int i = 1; i < rep.Length; i++) if (rep[i] != 0) anySet = true;
                Log("HID    page 0x" + dev.Page.ToString("X4") + " usage 0x" + dev.Usage.ToString("X2") +
                    "  report " + BitConverter.ToString(rep).Replace("-", " ") +
                    (rising.Count > 0 ? "   -> " + string.Join(" | ", NamedBits(rising).ToArray())
                                      : (anySet ? "   (no new bits, but bits still set)" : "   (release)")));
            }
            if (rising.Count == 0) return;

            if (devListener != null)
            {
                lastEventDevice = DeviceKey(dev);
                devListener(rising);
                return;
            }
            if (gNoise.Count > 0) rising.RemoveAll(delegate(string x) { return gNoise.Contains(x); });
            foreach (string id in rising) HandleDeviceEvent(id, dev);
        }

        void HandleDeviceEvent(string id, DevInfo dev)
        {
            if (devListener != null)
            {
                if (!id.StartsWith("HID")) return;   // calibration only wants HID report bits
                lastEventDevice = DeviceKey(dev);
                List<string> one = new List<string>();
                one.Add(id);
                devListener(one);
                return;
            }
            if (learn) return;
            if (!FromGKeyDevice(dev)) return;

            // display off / just woken up: ignore stray signals instead of running actions (see TrayApp.Power.cs)
            if (DeviceInputSuppressed()) { LogIgnored(id); DebugLog("DEVICE " + id + " ignored (display off or just woken)"); return; }
            DebugLog("DEVICE " + id + " (mode M" + mode + ")");

            if (mrId != null && id == mrId) { OnMrPressed(); return; }

            int newMode;
            if (modeIds.TryGetValue(id, out newMode)) { if (recState != 2) SetMode(newMode); return; } // an M key

            if (recState == 1)
            {
                int gn = GKeyNumber(id);
                if (gn > 0) StartRecording(gn);
                return;
            }
            if (recState == 2) return;

            Action act;
            if (LookupDev(CurrentMods(), id, out act)) { DebugLog("  -> runs an action"); RunAsync(act); }
            else DebugLog("  -> no action for this signal");
        }

        // adds the calibrated key name to each bit, e.g. "HID2:6.0 [M1]", or marks it as noise
        List<string> NamedBits(List<string> bits)
        {
            List<string> result = new List<string>();
            foreach (string b in bits)
            {
                string label = null;
                foreach (KeyValuePair<string, string> kv in gMap)
                    if (kv.Value == b) { label = kv.Key; break; }
                if (label == null && gNoise.Contains(b)) label = "noise";
                result.Add(label == null ? b : b + " [" + label + "]");
            }
            return result;
        }

        // "VID_046D&PID_C225" taken from the device name
        static string DeviceKey(DevInfo dev)
        {
            if (dev == null) return null;
            string n = dev.Name.ToUpperInvariant();
            int i = n.IndexOf("VID_");
            if (i < 0 || n.Length < i + 17) return null;
            return n.Substring(i, 17);
        }

        // "HID2:2.1" -> sortable number (byte * 8 + bit)
        static int BitOrder(string id)
        {
            try
            {
                int c = id.IndexOf(':');
                string[] p = id.Substring(c + 1).Split('.');
                return int.Parse(p[0]) * 8 + int.Parse(p[1]);
            }
            catch { return int.MaxValue; }
        }
    }
}
