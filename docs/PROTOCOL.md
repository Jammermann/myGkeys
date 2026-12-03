# What the Logitech G11 sends (observed)

This page documents what was observed on **one Logitech G11 (USB `046D:C225`)** using MyGKeys' own *Learn mode*. It is useful for contributors who want to support other keyboards. Nothing here is taken from Logitech documentation. MyGKeys does **not** hard-code any of the key positions below: the calibration wizards learn them.

## Interfaces seen by Windows

With the Logitech software not running, Windows lists (among others) these Logitech devices for the G11:

| Device | Raw Input type | Used for |
|---|---|---|
| `HID\VID_046D&PID_C225&MI_00&Col01` | Keyboard | Normal typing |
| `HID\VID_046D&PID_C225&MI_00&Col02` | HID, usage page `0xFF00`, usage `0x00` | **G-keys, M-keys, MR** |

The G, M and MR keys therefore never show up as keystrokes in a low-level keyboard hook; they have to be read as raw HID reports.

## Input reports

* Report ID **2**, 9 bytes including the report ID byte (as delivered by Windows Raw Input).
* A key press shows up as a bit that changes from 0 to 1; releasing it clears the bit (often a few 100 ms later, and sometimes in a second report).
* Observed examples (byte index counts the report ID as byte 0): `M1` = byte 6 bit 0, `M2` = byte 7 bit 1, `M3` = byte 8 bit 2, `MR` = byte 7 bit 6. G-keys were observed in the lower bytes of the report (for example bit 1 of byte 2).
* **Noise:** on the tested keyboard, bit 0 of byte 4 sometimes appears together with a real key press and sometimes stays set across reports. MyGKeys treats a bit as noise if it shows up for more than one key during calibration, and ignores it from then on.
* One physical press can produce several reports a short time apart. The calibration wizard therefore collects all bits for about 0.5 s per key and ignores events for 0.7 s after each key.

Identifiers used by MyGKeys: `HID<report id>:<byte>.<bit>`, e.g. `HID2:6.0`.

## Registering for the reports

The G-key interface has usage `0x00`. Windows rejects `RegisterRawInputDevices` for usage 0 unless the `RIDEV_PAGEONLY` flag is set, so MyGKeys registers the whole usage page (`0xFF00`) with `RIDEV_INPUTSINK | RIDEV_PAGEONLY`. Reports are delivered to a hidden message-only window as `WM_INPUT`. Only devices whose name contains `VID_046D` are considered, and after calibration only the calibrated device (`VID_046D&PID_C225`).

## M-key LEDs (unverified)

The program tries to light the LED of the active mode with a HID feature report, modelled on the command used by open-source drivers for this keyboard family (libg15):

```
Feature report ID 2:  02 04 <~mask> 00      mask: bit 0 = M1, bit 1 = M2, bit 2 = M3
```

It is sent with `HidD_SetFeature` to the calibrated `0xFF00` interface, padded to the feature report length reported by `HidP_GetCaps`. On the tested keyboard the call reported success. The LED behaviour itself has not been independently confirmed, so treat this as best effort.

## Logitech Gaming Software

While Logitech Gaming Software (tested: 9.04.49) is running it can turn G-key presses into its own keystrokes or macros. Close it while using MyGKeys.

## Adding another keyboard

1. Open **Learn mode** and press the keys of interest.
2. Look for lines starting with `HID`. The text after `->` is the identifier of the bit that was pressed.
3. If the keyboard sends the keys with a different report layout (for example key codes instead of bits), a different detection method than "bit goes from 0 to 1" is needed. This is implemented in `HandleReport` in `src/App/TrayApp.Input.cs`.
