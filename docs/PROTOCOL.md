# What the Logitech G11 sends (observed)

This page documents what was observed on **one Logitech G11 (USB `046D:C225`)** using myGkeys' own *Learn mode*. It is useful for contributors who want to support other keyboards. Nothing here is taken from Logitech documentation. myGkeys does **not** hard-code any of the key positions below: the calibration wizards learn them.

## Interfaces seen by Windows

With the Logitech software not running, Windows lists (among others) these Logitech devices for the G11:

| Device | Raw Input type | Used for |
|---|---|---|
| `HID\VID_046D&PID_C225&MI_00&Col01` | Keyboard | Normal typing |
| `HID\VID_046D&PID_C225&MI_00&Col02` | HID, usage page `0xFF00`, usage `0x00` | **G-keys, M-keys, MR** |

The G11 shows up in Windows as **two USB devices** that have the same parent (the keyboard has a built-in USB hub):

| USB device | Name in Device Manager | Contains |
|---|---|---|
| `VID_046D&PID_C225` | "G11 Keyboard" | The G, M and MR keys (the interfaces above) |
| `VID_046D&PID_C221` | "Gaming Keyboard" | The normal keys (`MI_00`, keyboard) and a second interface (`MI_01`) with a consumer-control collection (usage page `0x000C`) and a vendor-defined collection (usage page `0xFF00`, usage `0x01`) |

The G, M and MR keys therefore never show up as keystrokes in a low-level keyboard hook; they have to be read as raw HID reports.

## Input reports

* Report ID **2**, 9 bytes including the report ID byte (as delivered by Windows Raw Input).
* A key press shows up as a bit that changes from 0 to 1; releasing it clears the bit (often a few 100 ms later, and sometimes in a second report).
* Observed examples (byte index counts the report ID as byte 0): `M1` = byte 6 bit 0, `M2` = byte 7 bit 1, `M3` = byte 8 bit 2, `MR` = byte 7 bit 6. G-keys were observed in the lower bytes of the report (for example bit 1 of byte 2).
* **Noise:** on the tested keyboard, bit 0 of byte 4 sometimes appears together with a real key press and sometimes stays set across reports. myGkeys treats a bit as noise if it shows up for more than one key during calibration, and ignores it from then on.
* One physical press can produce several reports a short time apart. The calibration wizard therefore collects all bits for about 0.5 s per key and ignores events for 0.7 s after each key.

Identifiers used by myGkeys: `HID<report id>:<byte>.<bit>`, e.g. `HID2:6.0`.

## Registering for the reports

The G-key interface has usage `0x00`. Windows rejects `RegisterRawInputDevices` for usage 0 unless the `RIDEV_PAGEONLY` flag is set, so myGkeys registers the whole usage page (`0xFF00`) with `RIDEV_INPUTSINK | RIDEV_PAGEONLY`. That would also deliver the reports of every other device with a vendor-defined interface on that page, so every other usage found on the page (on the tested system `0x01` for the keyboard's media-key function and for the mouse receiver, and `0x02` for the receiver) is registered with `RIDEV_EXCLUDE`. Keyboards are registered separately (`0x01` / `0x06`). Reports are delivered to a hidden message-only window as `WM_INPUT`, and only devices whose name contains `VID_046D` and that are the G-key interface (see below) are used.

**Why the exclusions matter:** Windows appears to treat a report that arrives through a raw-input registration as user input. It resets the idle timer, so a periodic report from an interface that is registered can wake a display that is off and prevent a display from ever going to sleep. Before version 1.2.1 myGkeys registered the whole page, and also the consumer (`0x0C`) and digitizer (`0x0D`) pages, for all Logitech devices. While the display is off the keyboard and page registrations are removed (`RIDEV_REMOVE`). The exclusions cannot be removed (Windows answers error 1004, invalid flags) but they have no effect without the page registration; on the tested system the display stayed off for 16 minutes with only the exclusions left, until the mouse was moved.

## M-key LEDs

The program tries to light the LED of the active mode with a HID feature report, modelled on the command used by open-source drivers for this keyboard family (libg15):

```
Feature report ID 2:  02 04 <~mask> 00      mask: bit 0 = M1, bit 1 = M2, bit 2 = M3
```

It is sent with `HidD_SetFeature` to the calibrated `0xFF00` interface, padded to the feature report length reported by `HidP_GetCaps`. On the tested G11 the call succeeds and the M1/M2/M3 lights switch when the mode changes. Other keyboards have not been tested.

## Logitech Gaming Software

While Logitech Gaming Software (tested: 9.04.49) is running it can turn G-key presses into its own keystrokes or macros. Close it while using myGkeys.

## Adding another keyboard

1. Open **Learn mode** and press the keys of interest.
2. Look for lines starting with `HID`. The text after `->` is the identifier of the bit that was pressed.
3. If the keyboard sends the keys with a different report layout (for example key codes instead of bits), a different detection method than "bit goes from 0 to 1" is needed. This is implemented in `HandleReport` in `src/App/TrayApp.Input.cs`.

## Display wake-up (observed)

A debug log from the tested system showed the following while the display was off: a report on the vendor-defined interface (usage page `0xFF00`, usage `0x01`) of the keyboard's **other USB function** (`PID_C221`, "Gaming Keyboard", see above; not the G-key function `PID_C225`) arrived at the same moment as Windows' "time since last input" was reset (188 ms) and the display switched on. No key press and no myGkeys action was involved. Because myGkeys registers for the whole `0xFF00` usage page, it receives reports from every Logitech device that has such an interface (the keyboard's functions, the mouse receiver ...). Windows appears to treat a report on a registered interface as input. Version 1.1.1 therefore removes all raw-input registrations while the display is off (`RIDEV_REMOVE`) and registers again when it is on.

After that change the same system kept the display off for more than 30 minutes without a spontaneous wake-up (before: about 3 minutes). This is the most likely explanation and it matches the result, but it is not a proven root cause.

## Report layout (G15 family)

The G11 sends the same 9-byte report (report ID 2) as the Logitech G15 (version 1) as described by the Linux driver `hid-lg-g15`. Positions are `byte.bit`, counting the report ID as byte 0. The calibration of a G11 produced exactly these positions for all 22 keys, so they match the hardware:

| Key | Position | Key | Position | Key | Position |
|---|---|---|---|---|---|
| G1 | 1.0 | G7 | 2.0 | G13 | 1.2 |
| G2 | 2.1 | G8 | 3.1 | G14 | 2.3 |
| G3 | 3.2 | G9 | 4.2 | G15 | 3.4 |
| G4 | 4.3 | G10 | 5.3 | G16 | 4.5 |
| G5 | 5.4 | G11 | 6.4 | G17 | 5.6 |
| G6 | 6.5 | G12 | 7.5 | G18 | 8.6 |

M1 = 6.0, M2 = 7.1, M3 = 8.2, MR = 7.6. Bit `4.0` is not a key (the "noise" bit described above). The positions are not hard-coded in myGkeys; the calibration wizards learn them.

## Which device is the G-key interface

myGkeys accepts G/M/MR signals only from the HID collection with usage page `0xFF00`, usage `0x00` whose input reports are 9 bytes long (report ID 2 + 8 bytes) - on the tested G11 that is `HID\VID_046D&PID_C225&MI_00&Col02`. Other Logitech devices that are registered through the same usage page (the mouse receiver sends 20-byte reports with report ID 17 on usages 1 and 2, the normal-keyboard function `PID_C221` has usage 1) are ignored, in the calibration wizards as well as in normal use. Earlier versions did not do this, and a report from the mouse receiver arriving first could be stored as "the keyboard".

## F1-F12 emulation of the G-keys

In its default state the keyboard also sends ordinary keystrokes for the G-keys, from the keyboard collection of the G-key USB device (`PID_C225`, `MI_00`): G1-G12 send **F1-F12** (scan codes `0x3B`-`0x44`, `0x57`, `0x58`) and G13-G18 send **1-6** (`0x02`-`0x07`). This was observed in a Learn-mode log after Logitech Gaming Software had been uninstalled: each `HID` line was preceded by a `RAWKEY` line from the same press.

The emulation is switched off with a single HID **output report**: report ID `0x02` followed by 18 bytes of `0x00` (19 bytes in all), sent to the vendor-defined collection (usage page `0xFF00`, usage `0x00`). This is what Logitech's software did at start-up, and what the Linux driver does for the G15. myGkeys sends it with `HidD_SetOutputReport` (and with `WriteFile` if that fails), using the report length that `HidP_GetCaps` reports. On the tested G11 `HidD_SetOutputReport` did not succeed, while `WriteFile` with 19 bytes did (Learn mode: `ok (WriteFile, 19 bytes)`), and the keystrokes stopped afterwards. The driver notes that the keyboard can ignore the report in some situations, so myGkeys repeats it a few times. The setting is lost when the keyboard loses power, so myGkeys sends the command again at start, after the display or computer wakes up, after USB device changes, and whenever a keystroke from the G-key device shows that the emulation is on.

## Display that never goes to sleep (observed)

With version 1.2.0 the display did not go to sleep while myGkeys was running, but did without it. The cause was most likely the same as for the wake-ups above: periodic reports from other Logitech interfaces arrived through the registration of the whole `0xFF00` page and reset the idle timer. The debug log of version 1.1.1 showed such a report about 3 minutes after the display had turned off, so a display timeout longer than that interval is never reached. Version 1.2.1 excludes those usages. If the display still does not sleep, the debug log line `INPUT: idle time was reset` shows when the idle timer is reset.
