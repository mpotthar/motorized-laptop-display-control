<div align="center">

# Motorized Laptop Display Control

<img src="docs/bilder/en/titel.png" width="100%" alt="Motorized Laptop Display Control: app to rotate the screen of the Lenovo ThinkBook Plus G7 Auto Twist">

Windows app to rotate, open and close the motorized display<br>of the **Lenovo ThinkBook Plus Gen 7 Auto Twist** (G7, type 22A9)

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="https://img.shields.io/github/v/release/mpotthar/motorized-laptop-display-control?label=Version&color=2563eb" alt="Version"></a>
<a href="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/bauen.yml"><img src="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/bauen.yml/badge.svg?branch=main" alt="Build"></a>
<img src="https://img.shields.io/badge/Windows-11-2563eb" alt="Windows 11">
<a href="LICENSE"><img src="https://img.shields.io/github/license/mpotthar/motorized-laptop-display-control?color=2563eb" alt="MIT"></a>

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="docs/bilder/download.svg" width="290" alt="Download for Windows 11"></a>

[Website](https://mpotthar.github.io/motorized-laptop-display-control/) · [Rotate the screen](https://mpotthar.github.io/motorized-laptop-display-control/rotate-screen.html) · [Troubleshooting](https://mpotthar.github.io/motorized-laptop-display-control/screen-not-rotating.html) · [Deutsch](README.md)

</div>

Free, open-source app to control the hinge motor yourself: rotate, open and close the screen by click, hotkey or saved position, no voice command needed. The app follows your Windows language (English or German).

## Features

<div align="center">
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/drehen-dunkel.svg"><img src="docs/bilder/funktionen/en/drehen-hell.svg" width="204" alt="Rotate and tilt: with live angles"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/schnellfenster-dunkel.svg"><img src="docs/bilder/funktionen/en/schnellfenster-hell.svg" width="204" alt="Quick panel: right at the taskbar"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/favoriten-dunkel.svg"><img src="docs/bilder/funktionen/en/favoriten-hell.svg" width="204" alt="Favorites: for up to six positions"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/tasten-dunkel.svg"><img src="docs/bilder/funktionen/en/tasten-hell.svg" width="204" alt="Global hotkeys: freely assignable"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/modi-dunkel.svg"><img src="docs/bilder/funktionen/en/modi-hell.svg" width="204" alt="Modes: laptop, tablet and share"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/schutz-dunkel.svg"><img src="docs/bilder/funktionen/en/schutz-hell.svg" width="204" alt="Protection: angle limits and motor lock"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/anpassen-dunkel.svg"><img src="docs/bilder/funktionen/en/anpassen-hell.svg" width="204" alt="Adjustable: center, rotation step, opening angle"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/funktionen/en/design-dunkel.svg"><img src="docs/bilder/funktionen/en/design-hell.svg" width="204" alt="Themes: light, dark or high contrast"></picture>
</div>

<div align="center">

<img src="docs/bilder/en/demo.png" width="720" alt="Animation: the app rotates the display to saved positions, share mode and back">

</div>

## Movement

<img src="docs/bilder/drehung.svg" align="right" width="230" alt="Animation: the display rotates, seen from above">

The display rotates up to 180° to the left and 90° to the right. Both limits can be set lower.

- **Laptop** turns the display towards you.
- **Share** turns it to the person opposite.
- **Tablet** turns it around and lays it flat on the device. The only way back is **Laptop**, everything else is locked until then.

If the device reports a blockage, the app locks the motor until you release it.

<br clear="right">

## Installation

1. Download [Display.zip](../../releases/latest) and open it.
2. Run `Display.exe` in the **Display** folder. It is not code-signed, so Windows may show a warning. The checksum is in `SHA256.txt`.
3. Click **Install**.

> [!WARNING]
> Clear the space around the display before moving it. There is no emergency stop.

| Requirement | |
|---|---|
| Device | ThinkBook Plus G7 Auto Twist (type 22A9), tested with hinge firmware V24 |
| System | Windows 11 |
| Permissions | standard user account |
| Internet | not needed, the app makes no connections |

## Screenshots

| Favorites | Protection |
|:---:|:---:|
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/en/favoriten-dunkel.png"><img src="docs/bilder/en/favoriten-hell.png" width="420" alt="Favorites page"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/en/schutz-dunkel.png"><img src="docs/bilder/en/schutz-hell.png" width="420" alt="Protection page"></picture> |
| **Hotkeys** | **Quick panel** |
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/en/tasten-dunkel.png"><img src="docs/bilder/en/tasten-hell.png" width="420" alt="Hotkeys page"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/en/schnellfenster-dunkel.png"><img src="docs/bilder/en/schnellfenster-hell.png" width="420" alt="Quick panel"></picture> |

## Default hotkeys

| Hotkey | Action |
|---|---|
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>←</kbd> / <kbd>→</kbd> | Rotate |
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Home</kbd> | Center |
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>L</kbd> / <kbd>T</kbd> / <kbd>S</kbd> | Laptop / tablet / share |

## FAQ

**Does it work on other laptops?** No, only on the ThinkBook Plus G7 Auto Twist. `Display.exe --demo` lets you try the interface on any Windows 11 PC.

**How do I control the motor of the ThinkBook Plus Gen 7 Auto Twist?** Install the app, then pick the angle in the window, from the tray icon or with a hotkey.

**Can I rotate the screen without voice commands?** Yes, with mouse, touch or keyboard.

**The display does not rotate?** Usually the motor is locked, or the lid is not open enough or too far open. The app shows the reason.

[Report a bug or suggest an idea](../../issues/new/choose)

## Build

C# and WPF without third-party libraries, built with the compiler included in Windows 11:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Testen.ps1
```

`Display.exe --demo` runs without a device.

[Contributing](CONTRIBUTING.en.md) · [Device protocol](docs/device-protocol.md)

## License and liability

The software is provided free of charge and “as is”, without warranty of any kind. Use is at your own risk. Liability for damages, in particular to the device, its motor, hinge and display, and for loss of data is excluded to the maximum extent permitted by law. The [MIT License](LICENSE) is authoritative.

Unofficial project, not affiliated with Lenovo. Lenovo and ThinkBook are trademarks of their owners.
