// myGkeys - https://github.com/Jammermann/myGkeys - MIT License (see LICENSE)
using System;
using System.Drawing;
using System.Windows.Forms;

namespace myGkeys
{
    // The program's own icon (the one embedded in the exe), used in the title bars of the windows.
    static class AppIcon
    {
        static Icon cached;

        public static Icon Get()
        {
            if (cached == null)
            {
                try { cached = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                catch { }
            }
            return cached; // null if the exe has no icon: windows then just show the default one
        }
    }
}
