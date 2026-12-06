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
    // Hidden top-level window that receives WM_POWERBROADCAST (display on/off, suspend/resume).
    // A message-only window cannot be used here, so this one is a normal (never shown) window.
    class PowerWindow : NativeWindow
    {
        readonly Action<int, IntPtr> onPower;
        readonly Action onDevicesChanged;

        public PowerWindow(Action<int, IntPtr> onPower, Action onDevicesChanged)
        {
            this.onPower = onPower;
            this.onDevicesChanged = onDevicesChanged;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0218) // WM_POWERBROADCAST
            {
                try { onPower(m.WParam.ToInt32(), m.LParam); } catch { }
            }
            else if (m.Msg == 0x0219 && m.WParam.ToInt32() == 0x0007) // WM_DEVICECHANGE, DBT_DEVNODES_CHANGED
            {
                try { onDevicesChanged(); } catch { }
            }
            base.WndProc(ref m);
        }
    }
}
