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
    // ------------------------------------------------------------------
    // Texts. To add a language later: add another dictionary and pick it in T().
    // ------------------------------------------------------------------
    static class Loc
    {
        static readonly Dictionary<string, string> en = new Dictionary<string, string>
        {
            { "app.name", "myGkeys" },
            { "tray.text", "myGkeys - mode M{0}" },
            { "tray.recording", "myGkeys - recording macro" },
            { "macro.armed", "Macro recording: now press the G-key to record to (MR again cancels)." },
            { "macro.cancel", "Macro recording cancelled." },
            { "macro.started", "Recording {0} in mode M{1}. Type the keys, then press MR." },
            { "macro.saved", "Macro saved to {0} in mode M{1} ({2} key events)." },
            { "macro.empty", "Nothing was recorded." },
            { "menu.editor", "Edit keys..." },
            { "menu.mode", "Mode" },
            { "menu.learn", "Learn mode (show key codes)" },
            { "menu.calibrate", "Calibrate G-keys..." },
            { "menu.calibrateM", "Calibrate M-keys and MR..." },
            { "menu.file", "Open configuration file" },
            { "menu.reload", "Reload configuration" },
            { "menu.autostart", "Start with Windows" },
            { "menu.exit", "Exit" },
            { "menu.debug", "Write debug log (diagnostics)" },
            { "menu.fixfkeys", "Stop G-keys sending F1-F12" },
            { "tip.fkeys.ok", "Sent the command that makes the keyboard stop sending F1-F12 (and 1-6) for the G-keys." },
            { "tip.fkeys.fail", "Could not switch off the F-key mode of the G-keys: {0}" },
            { "menu.about", "About myGkeys..." },
            { "about.title", "About myGkeys" },
            { "about.version", "Version {0}" },
            { "about.desc", "Gives the G-keys of a Logitech G11 keyboard custom actions, with M1/M2/M3 modes and macro recording." },
            { "about.copyright", "Copyright (c) 2026 Jammermann aka Mr. ERI" },
            { "about.license", "Released under the MIT License." },
            { "about.runtime", ".NET Framework runtime {0}   |   Windows {1}" },
            { "about.folder", "Open settings folder" },
            { "about.ok", "OK" },
            { "tip.hookfail", "Could not start the keyboard hook." },
            { "tip.readfail", "Could not read configuration: {0}" },
            { "tip.loaded", "{0} entries loaded." },
            { "tip.loadedbad", "{0} entries loaded, {1} with errors. First bad line: {2}" },
            { "tip.notcal", "G-keys are not calibrated yet. Use 'Calibrate G-keys...' in the tray menu." },
            { "tip.calsaved", "Calibration saved ({0} keys)." },
            { "tip.calfail", "Could not identify: {0}. Run calibration again and press only those keys (Skip the others)." },
            { "cal.title", "Calibrate keys" },
            { "cal.prompt", "Press {0} on your keyboard now   ({1}/{2})" },
            { "cal.skip", "Skip this key" },
            { "cal.cancel", "Cancel" },
            { "learn.title", "myGkeys - Learn mode" },
            { "learn.copy", "Copy all" },
            { "learn.clear", "Clear" },
            { "learn.hint", "Press keys on the keyboard. Normal keys and raw reports from Logitech devices are listed below." },
            { "learn.nodev", "No Logitech HID devices were found." },
            { "learn.devs", "Logitech devices seen by Windows:" },
            { "ed.title", "myGkeys - Edit keys" },
            { "ed.save", "Save" },
            { "ed.close", "Close" },
            { "ed.saved", "Saved." },
            { "ed.tabAll", "All modes" },
            { "ed.tabAdv", "Advanced" },
            { "ed.key", "Key" },
            { "ed.action", "Action" },
            { "ed.value", "Value" },
            { "ed.none", "(none)" },
            { "ed.helpMode", "Actions used when the keyboard is in mode M{0}.  text = types the text (\\n = new line)  |  run = program, file, web page or command  |  shortcut = e.g. ctrl+c, win+d, MediaPlayPause  |  mode = switch mode: 1, 2, 3 or next  |  macro = recorded keys (record with the MR key)" },
            { "ed.helpAll", "Used for a key when the active mode (M1/M2/M3) has no action of its own for it." },
            { "ed.helpAdv", "One entry per line, for things the tables cannot show, e.g.  Shift+M1+G1 = run: cmd.exe   or   F13 = text: hi.  Modifiers: ctrl, alt, shift, win." }
        };

        public static string T(string key)
        {
            string v;
            return en.TryGetValue(key, out v) ? v : key;
        }
    }
}
