# Changelog

## 1.1.2

### Added

- **Application icon**: a blue circle with a white "G" (the same blue as the M1 tray icon). It is embedded in `myGkeys.exe` and shown in the title bar of the program's windows. The icon file is `assets/myGkeys.ico`; `tools/make-icon.py` regenerates it.
- **Windows manifest** (`assets/myGkeys.manifest`): states that the program runs as a normal user without administrator rights, and that it is designed for Windows 10 and 11. Programs without a manifest look unusual to Windows and to security software.

### Changed

- `build.bat` and `myGkeys.csproj` embed the icon and the manifest. The checksum of the exe therefore differs from 1.1.1; there is no change in how the program works.

## 1.1.1

### Fixed

- The display could still switch on by itself after it had been turned off. The debug log of an affected system showed that a report from the keyboard's other USB function (`PID_C221`, "Gaming Keyboard"; a vendor-defined HID interface, not a G-key) arrived at the very moment the display woke up, with no key press and no action involved. myGkeys listens to those interfaces through the Windows Raw Input API, and Windows appears to treat such a report as input when a program has registered for it. myGkeys now **stops listening to the keyboards' HID interfaces while the display is off** (and during suspend) and starts again when the display is back on. On the affected system the display then stayed off for more than 30 minutes without waking up by itself.

## 1.1.0

### Added

- **About** window at the bottom of the tray menu: version, author, license, repository link, runtime information, and a button that opens the settings folder.
- **Write debug log (diagnostics)** in the tray menu. When switched on, `%APPDATA%\myGkeys\debug.log` records G/M/MR signals, power notifications (display on/off, suspend/resume), how long ago the last input happened when the display turns on, and whether keyboard input occurred while the display was off (never which key, never typed text, and never the text of balloon messages). Intended for finding out why a screen wakes up by itself. The log is off whenever the program starts.

### Known issue

- On some systems the display may still switch on by itself after it was turned off by the power options. Fixed in 1.1.1.

## 1.0.1

### Fixed

- The screen could switch itself on after it had been turned off by the power options ("turn off the display"). Signals from the G/M/MR keys are now ignored while the display is off, during suspend, and for about two seconds after the display or the computer wakes up, so a stray report from the keyboard can no longer run an action. A real key press on the keyboard always ends the "display off" state.

### Added

- `ignored-events.log` in `%APPDATA%\myGkeys\`: a small diagnostic file with the identifiers of ignored signals (no typed text), to help find the cause if the problem persists.

### Changed

- The program is now called **myGkeys** (executable `myGkeys.exe`). Your settings, calibration and the autostart entry keep working because Windows treats the folder and registry names case-insensitively.
- License holder and file headers now name the author (Jammermann aka Mr. ERI) and the repository URL.

## 1.0.0

First public release.

- Custom actions for the G-keys (G1-G18) of the Logitech G11 without Logitech Gaming Software
- Actions: type text, run a program/file/URL/command, press a shortcut, switch mode, play a macro
- Three modes (M1/M2/M3) with the active mode shown in the tray icon; best-effort M-key LEDs
- Macro recording with the MR key
- Calibration wizards for the G-keys and the M/MR keys
- Edit-keys window, Learn mode (live key/HID log), start with Windows
