# Motorized Laptop Display Control

[Deutsch](README.md) · **English**

Windows app to rotate, open and close the motorized display of the **Lenovo ThinkBook Plus G7 Auto Twist** with a click, a hotkey or the tray icon. The user interface is in German.

**[Download](../../releases/latest)**

<img src="docs/bilder/steuerung-dunkel.png" width="720" alt="Main window with rotation ring, modes, lid, motor lock and favorites">

<img src="docs/bilder/schnellfenster-dunkel.png" width="300" alt="Quick panel, dark mode"> <img src="docs/bilder/schnellfenster-hell.png" width="300" alt="Quick panel, light mode">

## Features

- Rotate and tilt with live angles
- Quick panel at the taskbar
- Up to six favorite positions
- Customizable global hotkeys
- Adjustable center, rotation step, opening angle and angle limits
- Motor lock, also automatic after a blockage
- Light and dark mode, accent color, high contrast

## Installation

1. Download [Display.zip](../../releases/latest) and open it.
2. Run `Display.exe` in the **Display** folder. It is not code-signed, so Windows may show a warning. The checksum is in `SHA256.txt`.
3. Click **Installieren**.

> [!WARNING]
> Clear the space around the display before moving it. There is no emergency stop.

## Requirements

ThinkBook Plus G7 Auto Twist (type 22A9) with Windows 11. Tested with hinge firmware V24.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Testen.ps1
```

`Display.exe --demo` runs without a device.

## License

[MIT](LICENSE). Unofficial project, not affiliated with Lenovo. Lenovo and ThinkBook are trademarks of their owners.
