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
    class DevInfo
    {
        public string Name = "";
        public bool Logitech;
        public int Type;   // 0 mouse, 1 keyboard, 2 hid
        public int Page;
        public int Usage;

        public string Describe()
        {
            string t = Type == 2 ? "HID" : (Type == 1 ? "Keyboard" : (Type == 0 ? "Mouse" : "?"));
            if (Type == 2) t += string.Format(" page 0x{0:X4} usage 0x{1:X2}", Page, Usage);
            return t + "  " + Name;
        }
    }
}
