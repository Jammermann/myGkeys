# myGkeys

A small Windows tray program that gives the **G-keys (G1–G18)** of a **Logitech G11** keyboard custom actions, without the discontinued Logitech Gaming Software (LGS).

* Type a ready-made text, start a program or web page, press a keyboard shortcut, or play a recorded macro.
* Three modes (**M1 / M2 / M3**) give you up to 18 × 3 = **54 different actions**.
* Record macros on the keyboard itself with the **MR** key, just like in the original software.
* One small `.exe`, no installer, no third-party libraries. Everything is built from the source in this repository.

> **Hardware note:** myGkeys was developed and tested with a **Logitech G11** (USB `046D:C225`) on Windows 11. Other keyboards of the same family (for example the G15) may work through the calibration step, but this has **not** been tested.
> myGkeys is an independent project and is not affiliated with or endorsed by Logitech. Logitech and G11 are trademarks of Logitech.

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Build from source](#build-from-source)
- [First-time setup](#first-time-setup)
- [Using myGkeys](#using-mygkeys)
- [Configuration file](#configuration-file)
- [Troubleshooting](#troubleshooting)
- [How it works](#how-it-works)
- [Project structure](#project-structure)
- [Dependencies](#dependencies)
- [Privacy and security](#privacy-and-security)
- [Known limitations](#known-limitations)
- [Contributing](#contributing)
- [Credits](#credits)
- [License](#license)

## Features

| Feature | Description |
|---|---|
| G-key actions | `text` (types text, including æøå), `run` (program, file, URL or command), `shortcut` (e.g. `ctrl+c`, `win+d`, `MediaPlayPause`), `mode` (switch mode) and `macro` (recorded key sequence) |
| Three modes | Press **M1 / M2 / M3** on the keyboard (or pick the mode in the tray menu). The tray icon shows the active mode. |
| Fallback entries | An entry without a mode is used in every mode that has no entry of its own for that key |
| Modifier combinations | `Shift+`, `Ctrl+`, `Alt+`, `Win+` in front of a key give extra actions |
| Macro recording | **MR** → press a G-key → type keys → **MR** |
| Edit-keys window | A table per mode instead of editing a text file (the text file still works) |
| Calibration wizards | Learns which signal each G/M/MR key sends and ignores "noise" bits some keyboards send |
| Learn mode | A live log of key presses and raw HID reports, with a *Copy all* button for bug reports |
| Start with Windows | Optional, from the tray menu |
| M-key LEDs | Lights the M1/M2/M3 LED of the active mode (confirmed on a G11) |
| Works without Logitech software | Tells the keyboard to stop sending F1-F12 and 1-6 for the G-keys (the setup that Logitech's software did when it started), so no other software is needed |
| Display-off protection | Stops listening to the keyboards' HID interfaces while the display is off and ignores stray G/M/MR signals, so they cannot wake it up |
| Debug log | Optional, from the tray menu: records what the keyboard and Windows power notifications do, to find out why a screen wakes up |
| About box | Version, author, license, link to this repository, and a shortcut to the settings folder |

## Requirements

| | |
|---|---|
| Operating system | Windows 10 or Windows 11 (developed and tested on Windows 11) |
| Runtime | **.NET Framework 4.x** (version 4.8 or newer is built into Windows 10 1903 and later and into Windows 11, so normally nothing needs to be installed) |
| Language level | **C# 5** (no newer language features are used) |
| Keyboard | Logitech G11 |
| Other software | None. Close Logitech Gaming Software before using myGkeys. |

Exact versions used:

| Item | Version |
|---|---|
| Compiler used by `build.bat` | `csc.exe` from `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\` (the C# 5 compiler that is part of the .NET Framework 4.x installation) |
| Language version | C# 5 (the `.csproj` sets `<LangVersion>5</LangVersion>`; the code was also checked with `mcs -langversion:5`) |
| Target framework in `myGkeys.csproj` | .NET Framework 4.8 (`v4.8`) |
| Tested on | Windows 11 with the .NET Framework 4.8.x that ships with it, built with `build.bat` |
| Not tested | .NET Framework 4.0 – 4.7.x runtimes. The code is written for the 4.x API surface, but only 4.8 has been run. |

## Build from source

You do **not** need Visual Studio, the .NET SDK or any NuGet packages.

### Option A: `build.bat` (recommended)

1. Download the repository (green *Code* button → *Download ZIP*, or `git clone`).
2. Double-click **`build.bat`** (or run it from a command prompt).
3. The program is built to **`bin\myGkeys.exe`** and started. Use `build.bat nostart` to build without starting it.

`build.bat` calls the C# compiler that is already installed with Windows:

```bat
csc.exe /target:winexe /optimize+ /out:bin\myGkeys.exe ^
        /win32icon:assets\myGkeys.ico /win32manifest:assets\myGkeys.manifest ^
        /r:System.Windows.Forms.dll /r:System.Drawing.dll /recurse:src\*.cs
```

### Option B: Visual Studio / MSBuild

Open `myGkeys.csproj` in Visual Studio (any version that has the .NET Framework 4.8 targeting pack installed) or build it with MSBuild:

```bat
msbuild myGkeys.csproj /p:Configuration=Release
```

The result is `bin\Release\myGkeys.exe`. The project file is classic-style (no SDK-style project), lists the source files explicitly and sets `LangVersion` to 5. If you do not have the 4.8 targeting pack you can override it, for example `/p:TargetFrameworkVersion=v4.6.2`.

> `build.bat` is the path that has been verified on a real Windows 11 machine. The `.csproj` was checked for correct file list and XML syntax, but could not be run through MSBuild in the environment where the repository was prepared. Please open an issue if it does not build for you.

## First-time setup

1. If **Logitech Gaming Software** is installed, close it completely (also its tray icon), because it can take over the keyboard. You do not need it: myGkeys sets up the keyboard itself.
2. Start `myGkeys.exe`. A round icon with **M1** appears in the notification area (you may have to click the `^` arrow to see it).
3. Right-click the icon → **Calibrate G-keys...** and press **G1 … G18** when asked, one short press each. Use *Skip this key* for a key you do not need.
4. Right-click → **Calibrate M-keys and MR...** and press **M1, M2, M3 and MR**.
5. Double-click the icon (or right-click → **Edit keys...**) and enter the actions you want. **Save** applies them immediately.
6. Optional: right-click → **Start with Windows**. Put `myGkeys.exe` in a permanent folder first, because the autostart entry remembers its location.

Calibration is stored per user. Calibrate again if a key stops responding (for example after plugging the keyboard into another USB port).

## Using myGkeys

### Tray menu

| Item | What it does |
|---|---|
| **Edit keys...** | Opens the editor (double-clicking the icon does the same) |
| **Mode** | Switch between M1, M2 and M3 manually |
| **Calibrate G-keys...** | Teach the program G1–G18 |
| **Calibrate M-keys and MR...** | Teach the program M1, M2, M3 and MR |
| **Learn mode (show key codes)** | Opens a live log of key presses and raw device reports |
| **Open configuration file** | Opens `mygkeys.ini` in Notepad |
| **Reload configuration** | Re-reads the configuration file |
| **Write debug log (diagnostics)** | Switches the debug log on or off (see [Troubleshooting](#troubleshooting)) |
| **Stop G-keys sending F1-F12** | Sends the keyboard the command that switches off the F1-F12/1-6 keystrokes of the G-keys (done automatically at start; use this if a G-key still types a letter or opens something) |
| **Start with Windows** | Toggles autostart for the current user |
| **About myGkeys...** | Version and license information |
| **Exit** | Quits |

### The editor

One tab per mode (**M1**, **M2**, **M3**), a tab **All modes** (fallback entries) and a tab **Advanced** (free text, for entries the tables cannot show, such as `Shift+M1+G1 = ...` or normal keys such as `F13 = ...`).

For each key choose an **Action** and type the **Value**:

| Action | Value |
|---|---|
| `text` | The text to type. `\n` gives a new line. |
| `run` | A program, file, folder, URL or command, e.g. `notepad.exe`, `https://example.com`, `cmd.exe /k ipconfig` |
| `shortcut` | A key combination, e.g. `ctrl+c`, `ctrl+shift+s`, `win+d`, `MediaPlayPause`, `VolumeUp` |
| `mode` | `1`, `2`, `3` or `next` |
| `macro` | A recorded sequence (see below) |

Comments in the configuration file are not kept when you save from the editor.

### Recording a macro

1. Press **MR**. The tray icon gets a red dot.
2. Press the **G-key** the macro should be stored on (in the currently active mode).
3. **Type** the keys you want to record.
4. Press **MR** again. The macro is saved, and you can play it with that G-key.

Pressing MR again before step 2 cancels. Recording again on the same key replaces the old macro. Keys you type while recording are also delivered to the window that has focus (open Notepad first if you want to see them). Pauses between your keystrokes are **not** recorded; playback uses a short fixed delay. You can add pauses by hand (see below).

## Configuration file

Location: `%APPDATA%\myGkeys\mygkeys.ini` (actions) and `%APPDATA%\myGkeys\gkeys.ini` (calibration, written by the wizards).

```ini
# [modifier+][mode+]KEY = type: value
# (comments are whole lines starting with #)
M1+G1 = text: Hello from mode M1!
M2+G1 = text: Hello from mode M2!
# no mode = used in every mode that has no entry of its own
G3 = run: notepad.exe
G4 = shortcut: ctrl+shift+s
G5 = mode: next
Shift+M1+G1 = run: cmd.exe /k ipconfig
M1+G6 = macro: +LShiftKey +H -H -LShiftKey +E -E +Y -Y
```

The full reference (key names, shortcut syntax, macro syntax, resolution order) is in [docs/CONFIGURATION.md](docs/CONFIGURATION.md).

## Troubleshooting

* **The G-keys do nothing, although Learn mode shows `[G1]`, `[G2]` ... on the `HID` lines.** In Learn mode actions are never run, so first make sure **Learn mode** is switched off. Then check that the mode shown in the tray icon (M1/M2/M3) is the one that has your actions, or use the **All modes** tab. Finally run **Calibrate G-keys...** and **Calibrate M-keys and MR...** again; since 1.2.0 the calibration only uses the keyboard's G-key interface and ignores other Logitech devices such as a mouse receiver.
* **A G-key also does something else, for example G7 starts "caret browsing" in a web browser, or G1 opens a Help window.** In its default state the G11 sends **F1-F12** for G1-G12 and **1-6** for G13-G18, in addition to the signal myGkeys listens for (G7 = F7, which starts caret browsing in browsers). Logitech's software switched that off when it started. myGkeys now sends the same switch-off command: at start, after the display or the computer wakes up, when a USB device is connected or removed, and as soon as it sees such a keystroke coming from a G-key. You can also use **Stop G-keys sending F1-F12** in the tray menu. If it still happens, open **Learn mode**: the line `G-key F1-F12 emulation switch-off:` shows the result or the Windows error, and a `RAWKEY` line before each `HID` line means the keyboard still sends the keystrokes. Copy the log into an issue.

* **Nothing happens when I press a G-key.** Close Logitech Gaming Software, then open **Learn mode** and press the key. If a line starting with `HID` appears, the key is seen; it needs calibrating. If a name such as `[G3]` is shown at the end of the line, the key is calibrated and the problem is in the configuration. If nothing appears at all, copy the log (*Copy all*) and open an issue.
* **It works only sometimes.** Run **Calibrate G-keys...** again and press each key as one short press. The wizard removes "noise" bits that some keyboards send together with real key presses.
* **Mode does not change with M1–M3.** Run **Calibrate M-keys and MR...**. As a workaround, give any key the action `mode: next`.
* **An action does not work in an elevated (administrator) program.** Windows does not let a normal program send keystrokes to an elevated window. Run myGkeys as administrator if you need that.
* **The M-key LEDs do not follow the mode.** The LED command works on the tested G11 but may behave differently on other keyboards. The mode itself (shown in the tray icon) still works. Learn mode prints the LED result on its first lines.
* **The screen switches on by itself after it was turned off.** Since version 1.1.1 myGkeys stops listening to the keyboards' HID interfaces while the display is off, and ignores G/M/MR signals for about two seconds after it is back on. (A debug log from an affected system showed a report from the keyboard's second USB function arriving at the exact moment the display woke up.) If it still happens:
  1. Exit myGkeys from the tray menu and check whether the screen still wakes up. If it does, the cause is not myGkeys (for example a USB device or Windows itself).
  2. Start myGkeys, choose **Write debug log (diagnostics)** in the tray menu, turn the display off, and wait until it wakes up by itself. Then open `%APPDATA%\myGkeys\debug.log` (menu **About myGkeys... → Open settings folder**).
  3. Look at the lines just before `POWER display ON`. `KEYBOARD key ... from keyboard hardware` means the keyboard itself sent a key; `... injected by a program` means a program sent input; `DEVICE ... -> runs an action` means a G/M/MR signal ran an action. A large `time since last input` on the `ON` line means that no keyboard or mouse input woke the display.
  4. Read the lines you are going to share (it is your computer's log, so check it first), open an issue and paste the lines around the wake-up. The log contains no typed text and no names of normal keys. Switch the debug log off again afterwards.
* **The display does not go to sleep while myGkeys is running.** Something resets Windows' idle timer. Since 1.2.1 myGkeys only reads the keyboard's G-key interface (Windows counts reports from every registered interface as user input). To find out what is still going on: (1) open **Learn mode** and look at the `Register page ...` lines. Expected: `0xFF00 usage 0x00: ok` followed by `(exclude): ok` lines for the other usages. A `FAILED` line means Windows rejected an exclusion; copy the lines into an issue. (2) Switch on **Write debug log (diagnostics)**, leave the computer alone for a few minutes, and look for `INPUT: idle time was reset` lines in `debug.log`. If they appear while nobody touches the computer, the cause is a device that sends input (for example a mouse sensor that sees movement); the lines before it show what myGkeys saw. If nothing is logged, myGkeys is not the cause. (3) In an administrator Command Prompt, `powercfg /requests` lists programs that hold a request to keep the display or the system awake.
* **Antivirus warning.** myGkeys installs a keyboard hook and sends keystrokes, which some security programs treat as suspicious. Each release lists the SHA-256 of `myGkeys.exe`, so you can check that your download is the published file (`certutil -hashfile myGkeys.exe SHA256`). The program is not code-signed, so a new build has no reputation with Microsoft Defender yet and can be flagged by its machine-learning detection (for example `Trojan:Win32/Wacatac.B!ml`). Build it yourself from this source and read the code if in doubt, or report the false positive to Microsoft.

## How it works

* **G, M and MR keys** are *not* normal keyboard keys on this hardware. They arrive as reports on a separate vendor-defined HID interface. myGkeys receives them with the Windows **Raw Input** API (`RegisterRawInputDevices`, `WM_INPUT`) and treats every bit that changes from 0 to 1 in a report as a key press. The calibration wizard learns which bit belongs to which key. Only the G-key interface is registered: Windows counts every report that arrives through such a registration as user input, which would keep the display awake, so the other usages on the same vendor page are excluded.
* **Normal keys** (such as `F13`, and the keys recorded in a macro) use a low-level keyboard hook (`WH_KEYBOARD_LL`).
* **Output** (text, shortcuts, macros) is sent with `SendInput`. Text is sent as Unicode, so any character works regardless of the keyboard layout.
* **M-key LEDs** are set with `HidD_SetFeature`.
* **Keyboard setup:** at start (and after wake-up or USB changes) myGkeys sends the keyboard one HID output report (report ID 2 followed by 18 zero bytes), so that the G-keys stop typing F1-F12 and 1-6.

Details of what was observed on the G11 are in [docs/PROTOCOL.md](docs/PROTOCOL.md).

## Project structure

```
myGkeys/
├── myGkeys.csproj          Visual Studio / MSBuild project (C# 5, .NET Framework 4.8 target)
├── build.bat               Build with the compiler that ships with Windows
├── assets/
│   ├── myGkeys.ico         Application icon (embedded in the exe)
│   └── myGkeys.manifest    Windows manifest (runs without admin rights, Windows 10/11)
├── tools/
│   └── make-icon.py        Regenerates the icon (Python 3 + Pillow)
├── LICENSE                 MIT
├── README.md
├── CHANGELOG.md
├── docs/
│   ├── CONFIGURATION.md    Configuration file reference
│   └── PROTOCOL.md         What the G11 sends (observed), LED command, F-key switch-off command
└── src/
    ├── Program.cs                      Entry point, single-instance check
    ├── Properties/AssemblyInfo.cs      Assembly metadata
    ├── Localization/Loc.cs             All user-visible texts (English)
    ├── Config/Cfg.cs                   Configuration line parsing, default configuration
    ├── Devices/DevInfo.cs              Description of a raw-input device
    ├── Devices/RawWindow.cs            Hidden window that receives WM_INPUT
    ├── Devices/PowerWindow.cs          Hidden window that receives power notifications
    ├── UI/EditorForm.cs                The "Edit keys" window
    ├── UI/AboutForm.cs                 The "About" window
    ├── UI/AppIcon.cs                   The program's own icon, for the window title bars
    └── App/                            The tray application (one partial class, split by topic)
        ├── TrayApp.cs                  Startup, tray menu, modes, tray icon
        ├── TrayApp.Native.cs           Win32 declarations (P/Invoke)
        ├── TrayApp.Power.cs            Display off / suspend handling
        ├── TrayApp.Config.cs           Loading the configuration
        ├── TrayApp.Diagnostics.cs      Debug log and the About window
        ├── TrayApp.GKeyMode.cs         Switches off the F1-F12 emulation of the G-keys
        ├── TrayApp.Input.cs            Keyboard hook and raw HID input
        ├── TrayApp.Macro.cs            MR macro recording
        ├── TrayApp.Calibration.cs      Calibration wizards
        ├── TrayApp.Learn.cs            Learn-mode window
        └── TrayApp.Actions.cs          Typing text, shortcuts, macros, running programs
```

The only resource files are the application icon and the manifest in `assets/`, embedded by `build.bat` (or by `myGkeys.csproj`). The tray icon, which shows the active mode, is drawn in code.

### Adding a language

All user-visible texts are in `src/Localization/Loc.cs`. Add another dictionary next to the English one and select it in `Loc.T()`. The configuration keywords (`text`, `run`, `shortcut`, `mode`, `macro`) stay in English.

## Dependencies

myGkeys has **no external libraries and no NuGet packages**.

| Kind | What |
|---|---|
| .NET Framework assemblies | `mscorlib`, `System`, `System.Drawing`, `System.Windows.Forms` (all part of the .NET Framework 4.x) |
| Windows system libraries (P/Invoke) | `user32.dll`, `kernel32.dll`, `hid.dll` |
| Windows registry | `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, value `myGkeys` (only when *Start with Windows* is enabled) |
| Files written | `%APPDATA%\myGkeys\mygkeys.ini`, `%APPDATA%\myGkeys\gkeys.ini`, and, only in some situations, `ignored-events.log` and `debug.log` (see [Privacy and security](#privacy-and-security)) |

## Privacy and security

* myGkeys has **no network code** and sends nothing anywhere.
* It installs a global keyboard hook. That hook looks at key presses only to match the keys you configured and, while a macro is being recorded, to record them. The only things written to disk are your configuration, the macros you record (stored in `mygkeys.ini` as readable key names, so do not type passwords while recording), and a small diagnostic file, `ignored-events.log` (at most about 64 KB). That file only contains a time stamp and an identifier such as `HID2:4.1` for G/M/MR signals that were ignored while the display was off, never typed text. When you switch on **Write debug log**, `debug.log` (about 256 KB at most, then rotated to `debug.old.log`) also records G/M/MR signal identifiers, power events (display on/off, suspend/resume), the hardware names of the Logitech devices, the program and Windows version, and *that* a keyboard key event or a balloon message happened (never which key, never the text of the message). The debug log is off whenever the program starts. It contains no typed text or configuration lines, but read it before you share it in an issue, as you would with any log file.
* **Learn mode** shows key presses in its own window only; the text is not saved unless you copy it yourself.
* Because the source is short and has no dependencies, you are encouraged to read it and build the program yourself.

## Known limitations

* Windows only. Tested with one Logitech G11 only.
* The command that switches off the F1-F12 emulation is the one used for the Logitech G15 by the open-source Linux driver (the G11 is the same design without the LCD). Confirmed on one G11, where Windows accepted it as a 19-byte write to the G-key interface. If it does not work on your keyboard, Learn mode and the debug log show the error from Windows.
* Macros do not record pauses or mouse actions.
* While recording, the keys you type are not blocked from reaching the active window.
* The M-key LED command is based on the protocol used by the older Logitech software. It is confirmed on one G11 (the lights follow the active mode), but not on other keyboards.
* Signals from the G/M/MR keys are ignored while the display is off (and for about two seconds after), so these keys cannot be used to do something with the screen off.
* The user interface is English only (see *Adding a language*).

## Contributing

Issues and pull requests are welcome. Please keep the code compatible with **C# 5 and .NET Framework 4.x** (no string interpolation, `?.`, `nameof`, `out var`, expression-bodied members, `async/await` and so on), and do not add third-party dependencies. A quick check without Windows is possible with Mono:

```sh
mcs -langversion:5 -target:winexe -r:System.Windows.Forms.dll -r:System.Drawing.dll $(find src -name "*.cs")
```

When reporting a problem with a key, include the output of **Learn mode → Copy all**.

## Credits

The layout of the keyboard's G/M/MR report and the command that switches off the F1-F12 emulation of the G-keys were identified with the help of the documentation and source of the Linux kernel driver `hid-lg-g15` (Hans de Goede and contributors). Only protocol facts are used; none of its code is included here.

The application icon is generated by `tools/make-icon.py`. The letter "G" is drawn with *DejaVu Sans Bold* (a free font, Bitstream Vera license).

## License

[MIT](LICENSE). Copyright (c) 2026 Jammermann aka Mr. ERI.
