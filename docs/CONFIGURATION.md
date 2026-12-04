# Configuration reference

myGkeys keeps two files in `%APPDATA%\myGkeys\`:

| File | Written by | Purpose |
|---|---|---|
| `mygkeys.ini` | You, the *Edit keys* window, and macro recording | What each key does |
| `gkeys.ini` | The calibration wizards | Which signal belongs to which G/M/MR key |
| `debug.log` | The program (only while *Write debug log* is switched on) | Diagnostics for investigating problems such as a display that wakes up; no typed text; rotated at about 256 KB |
| `ignored-events.log` | The program | Diagnostics: G/M/MR signals that were ignored while the display was off (time stamp and identifier only; the file is kept under about 64 KB; safe to delete) |

Use **Open configuration file** in the tray menu to edit `mygkeys.ini` by hand, then **Reload configuration**. (Saving from the *Edit keys* window reloads automatically.)

## Line format

```
[modifier+][mode+]KEY = type: value
```

* Blank lines and lines starting with `#` or `;` are ignored. Comments must be on their own line; a `#` later in a line is part of the value.
* Keywords are case-insensitive.
* The line is split at the first `=`, and the type is the text up to the next `:`. The value is everything after that colon (it may contain `:` and `=`).

### KEY

| Form | Example | Meaning |
|---|---|---|
| G-key | `G1` … `G18` | A calibrated G-key |
| Normal key | `F13`, `Escape`, `A` | Any name from `System.Windows.Forms.Keys`; also `vk124` (decimal virtual-key code) and the aliases `enter`, `esc`, `del`, `ins`, `pgup`, `pgdn`, `play`. A single digit such as `5` means the number key. |
| Raw bit (advanced) | `HID2:2.1` | Bit 1 of byte 2 in input report 2, for keys that were not calibrated |
| Raw scan code (advanced) | `RAWKEY:68` | A key from a Logitech device that Windows reports without a virtual-key code (hex scan code) |

A normal key that has an entry is **swallowed**: its original function is replaced by your action. G-keys are not normal keys, so nothing is swallowed there.

### Modifiers and modes

Prefix the key with any of these, joined by `+`:

| Prefix | Meaning |
|---|---|
| `ctrl+`, `alt+`, `shift+`, `win+` | The modifier must be held when the key is pressed. The held modifiers have to match the entry exactly. |
| `M1+`, `M2+`, `M3+` | The entry only applies while that mode is active |

Examples: `G1`, `Shift+G1`, `M2+G1`, `Ctrl+Alt+M3+G4`.

**Resolution order:** for the active mode the program first looks for an entry with that mode (`M2+G1`) and then for an entry without a mode (`G1`).

### Types

| Type | Value | Notes |
|---|---|---|
| `text` | The text to type | `\n` gives Enter. Sent as Unicode, so any character works. Waits (up to 2 s) until the modifier keys you hold have been released. |
| `run` | Program, file, folder, URL or command with arguments | If the value starts with `"` the quoted part is the program and the rest are arguments; otherwise the program ends at the first space. Started through the Windows shell, so URLs and documents work. |
| `shortcut` | `mod+mod+key` | Modifiers: `ctrl`, `alt`, `shift`, `win`. The last item is a key name (see above), e.g. `ctrl+shift+s`, `win+d`, `MediaPlayPause`, `VolumeUp`. |
| `mode` | `1`, `2`, `3` or `next` | Switches the active mode (`m1`, `m2`, `m3` also work). |
| `macro` | Key events separated by spaces | `+Key` presses a key, `-Key` releases it, `w200` waits 200 ms. Key names as above. |

Example macro, typing "Hey" (Shift down, H, Shift up, E, Y), with a pause after the first letter:

```
M1+G6 = macro: +LShiftKey +H -H -LShiftKey w200 +E -E +Y -Y
```

Keywords from the first, Norwegian-language version are still accepted as aliases: `tekst` (= `text`), `kjør`/`kjor` (= `run`), `snarvei` (= `shortcut`).

## Entries that show an error

If a line cannot be understood, the tray icon shows a balloon with the number of bad lines and the first one. Typical causes: a missing `:` after the type, an unknown type, an unknown key name, or an unknown modifier.

Entries for `G1`…`G18` are skipped (and not counted as errors) while the G-keys have not been calibrated. If nothing at all has been calibrated yet, a hint balloon tells you to run the calibration.

## `gkeys.ini` (calibration)

Written by the wizards; normally you never edit it. The values below are only an example of the format; your bits will differ.

```
device=VID_046D&PID_C225
noise=HID2:4.0
G1=HID2:2.0
...
M1=HID2:6.0
MR=HID2:7.6
```

* `device` – only reports from this device are used for G/M/MR keys.
* `noise` – bits that are always ignored (bits that showed up for several different keys during calibration).
* `Gn`, `Mn`, `MR` – the bit (`HID<report id>:<byte>.<bit>`) that means "this key was pressed".

Delete the file to start from scratch, then calibrate again.
