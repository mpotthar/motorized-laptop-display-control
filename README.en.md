# Motorized Laptop Display Control

[Deutsch](README.md) · **English**

Windows app to rotate, open and close the motorized display of the **Lenovo ThinkBook Plus G7 Auto Twist** with a click, a keyboard shortcut or the icon next to the clock. Small and fast, no voice commands, no account, no internet connection. The app itself is in German.

**[Download](../../releases)**

<img src="docs/bilder/steuerung-dunkel.png" width="720" alt="Main window in dark mode with the rotation ring, modes, lid controls, motor lock and favorites">

<img src="docs/bilder/schnellfenster-dunkel.png" width="300" alt="Quick panel in the style of the Windows 11 quick settings, dark mode"> <img src="docs/bilder/schnellfenster-hell.png" width="300" alt="The same quick panel in light mode">

## Getting started

1. Download **Display.zip** from the [releases page](../../releases) and open it.
2. Double-click **Display.exe** in the **Display** folder. The file is not code-signed, so Windows may warn you. Compare its checksum with `SHA256.txt` first.
3. Click **Installieren** (install). No administrator rights needed, and nothing moves during installation.

## Features

- **Rotate and tilt** with buttons, arrow keys or by dragging the ring, with live angles
- **Quick panel** at the tray icon
- **Favorites:** save up to six positions and return to them with one click
- **Global hotkeys** that you can change
- **Opening angle** and **rotation step** adjustable
- **Safety:** motor lock, angle limits, pause between movements, automatic lock after a blockage
- Follows light and dark mode, accent color and high contrast

## Please note

> [!WARNING]
> Keep the area around the display clear before you move it. There is no emergency stop. Turn on the **motor lock** (Motorsperre) when you are away.

- Only the ThinkBook Plus G7 Auto Twist (type 22A9) with Windows 11 is supported. Tested with hinge firmware V24.
- The new interface of version 2.0 has only been tested in demo mode so far, not on the device.

## Build it yourself

You only need Windows 11. The compiler is part of the .NET Framework 4.8 that ships with it.

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Testen.ps1
```

`Display.exe --demo` runs the app without a device.

## License

[MIT](LICENSE), no warranty. Unofficial project, not made by or affiliated with Lenovo. Lenovo and ThinkBook are trademarks of their owners and are named only to describe the supported device.
