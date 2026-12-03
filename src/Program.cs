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
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "MyGKeys_SingleInstance", out created))
            {
                if (!created) return; // already running
                Application.EnableVisualStyles();
                Application.Run(new TrayApp());
            }
        }
    }
}
