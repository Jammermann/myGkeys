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
    partial class TrayApp : ApplicationContext
    {
        // ---------------- State ----------------
        NotifyIcon tray;
        ToolStripMenuItem learnItem, autoItem;
        ToolStripMenuItem[] modeItems = new ToolStripMenuItem[4];
        IntPtr iconHandle = IntPtr.Zero;
        int mode = 1;                                                            // active mode M1..M3
        Dictionary<long, Action> vkMap = new Dictionary<long, Action>();        // normal keys
        Dictionary<string, Action> devMap = new Dictionary<string, Action>();   // raw device events (G-keys)
        Dictionary<string, string> gMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); // G1 / M1 -> HID2:2.1
        Dictionary<string, int> modeIds = new Dictionary<string, int>();         // HID2:3.5 -> 1 (the M keys)
        HashSet<uint> swallowed = new HashSet<uint>();
        Dictionary<IntPtr, DevInfo> devCache = new Dictionary<IntPtr, DevInfo>();
        Dictionary<string, byte[]> prevReports = new Dictionary<string, byte[]>();
        LowLevelKeyboardProc proc;
        IntPtr hook = IntPtr.Zero;
        RawWindow rawWindow;
        string configPath, gkeysPath;
        List<string> regLog = new List<string>();
        HashSet<string> gNoise = new HashSet<string>();   // bits to ignore (learned by calibration)
        string gDevice = null;      // e.g. VID_046D&PID_C225, set by calibration
        string lastEventDevice = null;
        string ledStatus = "(not tried)";
        bool learn = false;
        Action<List<string>> devListener = null;
        Form learnForm;
        TextBox learnBox;
        EditorForm editorForm;
        Control sync;   // used to run things on the UI thread
        string mrId = null;                       // the MR key (macro record)
        int recState = 0;                         // 0 idle, 1 waiting for a G-key, 2 recording
        int recKey, recMode;
        List<string> recEvents = new List<string>();
        HashSet<uint> recDown = new HashSet<uint>();

        public TrayApp()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appData, "myGkeys");
            Directory.CreateDirectory(dir);
            configPath = Path.Combine(dir, "mygkeys.ini");
            gkeysPath = Path.Combine(dir, "gkeys.ini");
            InitDiagnostics();
            MigrateOldVersion(Path.Combine(appData, "GTaster"));
            if (!File.Exists(configPath)) File.WriteAllText(configPath, Cfg.DefaultConfig(), new UTF8Encoding(true));

            sync = new Control();
            IntPtr syncHandle = sync.Handle; // forces the handle to be created on the UI thread

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(Loc.T("menu.editor"), null, delegate { ShowEditor(); });

            ToolStripMenuItem modeMenu = new ToolStripMenuItem(Loc.T("menu.mode"));
            for (int m = 1; m <= 3; m++)
            {
                int mm = m;
                modeItems[m] = new ToolStripMenuItem("M" + m);
                modeItems[m].Click += delegate { SetMode(mm); };
                modeMenu.DropDownItems.Add(modeItems[m]);
            }
            menu.Items.Add(modeMenu);
            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(Loc.T("menu.calibrate"), null, delegate { StartCalibration(1, 18); });
            menu.Items.Add(Loc.T("menu.calibrateM"), null, delegate { StartCalibration(19, 22); });
            menu.Items.Add(Loc.T("menu.fixfkeys"), null, delegate { DisableFKeyEmulation("tray menu", true); });
            learnItem = new ToolStripMenuItem(Loc.T("menu.learn"));
            learnItem.CheckOnClick = true;
            learnItem.CheckedChanged += delegate { SetLearn(learnItem.Checked); };
            menu.Items.Add(learnItem);
            debugItem = new ToolStripMenuItem(Loc.T("menu.debug"));
            debugItem.CheckOnClick = true;
            debugItem.CheckedChanged += delegate { SetDebug(debugItem.Checked); };
            menu.Items.Add(debugItem);
            menu.Items.Add(Loc.T("menu.file"), null, delegate { OpenConfig(); });
            menu.Items.Add(Loc.T("menu.reload"), null, delegate { LoadConfig(true); RegisterDevices(); });
            autoItem = new ToolStripMenuItem(Loc.T("menu.autostart"));
            autoItem.Click += delegate { SetAutostart(!IsAutostart()); };
            menu.Items.Add(autoItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Loc.T("menu.about"), null, delegate { ShowAbout(); });
            menu.Items.Add(Loc.T("menu.exit"), null, delegate { ExitApp(); });
            menu.Opening += delegate { autoItem.Checked = IsAutostart(); };

            tray = new NotifyIcon();
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowEditor(); };
            SetMode(1);

            MigrateAutostart();
            LoadConfig(false);

            proc = HookCallback;
            hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) Tip(Loc.T("tip.hookfail"));

            rawWindow = new RawWindow(OnRawInput);
            RegisterDevices();
            InitPower();
            SetModeLed(mode);
            DisableFKeyEmulation("startup", false);
        }

        // Settings from the earlier "GTaster" version are copied over once.
        void MigrateOldVersion(string oldDir)
        {
            try
            {
                if (!Directory.Exists(oldDir)) return;
                string oldIni = Path.Combine(oldDir, "gtaster.ini");
                string oldKeys = Path.Combine(oldDir, "gkeys.ini");
                if (!File.Exists(configPath) && File.Exists(oldIni)) File.Copy(oldIni, configPath);
                if (!File.Exists(gkeysPath) && File.Exists(oldKeys)) File.Copy(oldKeys, gkeysPath);
            }
            catch { }
        }

        // If the old version was set to start with Windows, switch that over to this program.
        void MigrateAutostart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null || k.GetValue("GTaster") == null) return;
                    k.DeleteValue("GTaster", false);
                    k.SetValue("myGkeys", "\"" + Application.ExecutablePath + "\"");
                }
            }
            catch { }
        }


        // ---------------- Modes (M1 / M2 / M3) ----------------
        void SetMode(int m)
        {
            if (m < 1 || m > 3) return;
            bool changed = m != mode || iconHandle == IntPtr.Zero;
            mode = m;
            for (int i = 1; i <= 3; i++) modeItems[i].Checked = (i == m);
            if (!changed) return;

            DebugLog("MODE -> M" + m);
            UpdateIcon();
            SetModeLed(m);
        }

        void UpdateIcon()
        {
            IntPtr newHandle;
            Icon icon = MakeIcon(mode, recState != 0, out newHandle);
            tray.Icon = icon;
            if (iconHandle != IntPtr.Zero) DestroyIcon(iconHandle);
            iconHandle = newHandle;
            tray.Text = recState == 0 ? string.Format(Loc.T("tray.text"), mode) : Loc.T("tray.recording");
        }

        // target 1..3, or 0 = next mode. Safe to call from any thread.
        void RequestMode(int target)
        {
            sync.BeginInvoke(new Action(delegate { SetMode(target == 0 ? (mode % 3) + 1 : target); }));
        }

        // Best effort: light the M1/M2/M3 LED on the keyboard (the same command the old Logitech driver used).
        void SetModeLed(int m)
        {
            if (rawWindow == null || (gKeyDevices.Count == 0 && string.IsNullOrEmpty(gDevice))) return;
            List<string> paths = new List<string>();
            foreach (DevInfo d in LogitechDevices())
                if (d.Type == 2 && d.Page != 1 && FromGKeyDevice(d)) paths.Add(d.Name);
            if (paths.Count == 0) return;
            byte leds = (byte)(1 << (m - 1));
            ThreadPool.QueueUserWorkItem(delegate
            {
                string result = "failed";
                foreach (string p in paths)
                {
                    string r = TrySetLed(p, leds);
                    result = r;
                    Log("LED  " + p + " -> " + r);
                    DebugLog("LED  " + r);
                    if (r == "ok") break;
                }
                ledStatus = result;
            });
        }

        static string TrySetLed(string path, byte leds)
        {
            IntPtr h = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return "could not open, error " + Marshal.GetLastWin32Error();
            try
            {
                int len = 4;
                IntPtr pre;
                if (HidD_GetPreparsedData(h, out pre))
                {
                    IntPtr caps = Marshal.AllocHGlobal(128);
                    try
                    {
                        if (HidP_GetCaps(pre, caps) == 0x00110000) len = (ushort)Marshal.ReadInt16(caps, 8); // FeatureReportByteLength
                    }
                    finally { Marshal.FreeHGlobal(caps); HidD_FreePreparsedData(pre); }
                }
                if (len <= 0) return "no feature report on this interface";
                byte[] data = new byte[len];
                byte[] src = new byte[] { 0x02, 0x04, (byte)(~leds), 0x00 };
                for (int i = 0; i < src.Length && i < len; i++) data[i] = src[i];
                if (HidD_SetFeature(h, data, (uint)len)) return "ok";
                return "SetFeature failed, error " + Marshal.GetLastWin32Error() + " (report length " + len + ")";
            }
            finally { CloseHandle(h); }
        }


        // ---------------- Tray helpers ----------------
        void Tip(string text)
        {
            DebugLog("BALLOON message shown (text not logged)");
            try
            {
                tray.BalloonTipTitle = Loc.T("app.name");
                tray.BalloonTipText = text;
                tray.ShowBalloonTip(2500);
            }
            catch { }
        }

        // Tray icon showing the active mode, e.g. "M2"
        static Icon MakeIcon(int mode, bool recording, out IntPtr handle)
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                Color c = mode == 1 ? Color.FromArgb(0, 150, 200) : (mode == 2 ? Color.FromArgb(40, 160, 80) : Color.FromArgb(210, 120, 20));
                using (Brush b = new SolidBrush(c))
                    g.FillEllipse(b, 0, 0, 31, 31);
                using (Font f = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("M" + mode, f, Brushes.White, new RectangleF(0, 1, 32, 32), sf);
                }
                if (recording)
                {
                    g.FillEllipse(Brushes.White, 17, 0, 15, 15);
                    g.FillEllipse(Brushes.Red, 19, 2, 11, 11);
                }
            }
            handle = bmp.GetHicon();
            bmp.Dispose();
            return Icon.FromHandle(handle);
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static bool IsAutostart()
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("myGkeys") != null; }
            catch { return false; }
        }

        static void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (on) k.SetValue("myGkeys", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("myGkeys", false);
                }
            }
            catch { }
        }

        void ExitApp()
        {
            DebugLog("exit");
            if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
            ShutdownPower();
            tray.Visible = false;
            tray.Dispose();
            if (iconHandle != IntPtr.Zero) DestroyIcon(iconHandle);
            Application.Exit();
        }
    }
}
