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
    // Hidden message-only window that receives WM_INPUT
    class RawWindow : NativeWindow
    {
        readonly Action<IntPtr> onInput;

        public RawWindow(Action<IntPtr> onInput)
        {
            this.onInput = onInput;
            CreateParams cp = new CreateParams();
            cp.Parent = new IntPtr(-3); // HWND_MESSAGE
            CreateHandle(cp);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x00FF) // WM_INPUT
            {
                try { onInput(m.LParam); } catch { }
            }
            base.WndProc(ref m);
        }
    }
}
