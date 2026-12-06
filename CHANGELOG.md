# Changelog

## 1.2.1

### Fixed

- The display could stay on and never go to sleep while myGkeys was running (and, before 1.1.1, switch itself on). myGkeys registered for the whole vendor usage page `0xFF00` and for the pages `0x0C` and `0x0D` of every Logitech HID interface, so it also received the periodic reports of other interfaces (the keyboard's media-key interface, the mouse receiver ...). Windows appears to count every report that arrives through a raw-input registration as user input, which resets the idle timer. Now only the G-key interface is read: the vendor page is registered once and the other usages on it are excluded (`RIDEV_EXCLUDE`); the consumer and digitizer pages are no longer registered. The registrations are refreshed when USB devices are connected or removed. Confirmed on a G11 system: the display went to sleep after the set 60 seconds and stayed off for 16 minutes until the mouse was moved.

### Added

- With the debug log on, a line `INPUT: idle time was reset` is written whenever the system's idle time starts over, so it can be seen when and how often something resets the idle timer. Learn mode lists the registrations (`Register page ...`), including the excluded usages.

### Documentation

- README and `docs/PROTOCOL.md`: the M-key LEDs are confirmed on a G11 (the lights follow the active mode). The README now also describes the keyboard set-up command that switches off the F1-F12 emulation of the G-keys.

## 1.2.0

### Fixed

- After Logitech Gaming Software had been uninstalled and the keyboard had been powered off, the G-keys also typed **F1-F12** (G1-G12) and **1-6** (G13-G18). Pressing G7 in a web browser, for example, started "caret browsing", and the stray keystrokes could disturb the configured actions. That is the keyboard's default state; Logitech's software used to switch it off when it started. myGkeys now sends the same command itself (HID output report 2 with 18 zero bytes to the G-key interface): at start, when the display or the computer wakes up, when a USB device is connected or removed, after calibration, and as soon as a keystroke from the G-key device is seen.

- The G-keys could stop working although Learn mode still showed them as calibrated (`[G1]`...). The calibration listened to *every* Logitech device, so a report from another one, for example the mouse receiver, could be mixed into a key or stored as "the keyboard". All G/M/MR signals were then silently ignored until the next calibration. Now only the G-key interface (usage page `0xFF00`, usage `0`) is used, both for calibration and in normal use, and a wrongly saved device is corrected automatically when the keyboard is found. The command to stop the F1-F12 emulation is also sent twice and, at start, after a short delay, because the keyboard can ignore the first one.

### Added

- **Stop G-keys sending F1-F12** in the tray menu, to send the command by hand and see the result.
- Learn mode shows the result of the command (`G-key F1-F12 emulation switch-off`), and the debug log records the attempts (`F-KEY`).

### Notes

- Confirmed on a Logitech G11: Windows accepts the command as a 19-byte write to the G-key interface (`G-key F1-F12 emulation switch-off: ok (WriteFile, 19 bytes)` in Learn mode), and the G-keys then stop sending F1-F12 and 1-6. If it does not work on your keyboard, the Windows error code is shown in Learn mode and in the debug log.

## 1.1.2

### Added

- **Application icon**: a blue circle with a white "G" (the same blue as the M1 tray icon). It is embedded in `myGkeys.exe` and shown in the title bar of the program's windows. The icon file is `assets/myGkeys.ico`; `tools/make-icon.py` regenerates it.
- **Windows manifest** (`assets/myGkeys.manifest`): states that the program runs as a normal user without administrator rights, and that it is designed for Windows 10 and 11. Programs without a manifest look unusual to Windows and to security software.

### Changed

- `build.bat` and `myGkeys.csproj` embed the icon and the manifest. The checksum of the exe therefore differs from 1.1.1; there is no change in how the program works.

## 1.1.1

### Fixed

- The display could still switch on by itself after it had been turned off. The debug log of an affected system showed that a report from the keyboard's other USB function (`PID_C221`, "Gaming Keyboard"; a vendor-defined HID interface, not a G-key) arrived at the very moment the display woke up, with no key press and no action involved. myGkeys listens to those interfaces through the Windows Raw Input API, and Windows appears to treat such a report as input when a program has registered for it. myGkeys now **stops listening to the keyboards' HID interfaces while the display is off** (and during suspend) and starts again when the display is back on. On the affected system the display then stayed off without waking up by itself.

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
