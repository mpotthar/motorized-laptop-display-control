<div align="center">

# Motorized Laptop Display Control

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/titel-dunkel.png"><img src="docs/bilder/titel-hell.png" width="100%" alt="App icon, main window and quick panel"></picture>

Windows app to rotate, open and close the motorized display<br>of the **Lenovo ThinkBook Plus G7 Auto Twist**

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="https://img.shields.io/github/v/release/mpotthar/motorized-laptop-display-control?label=Version&color=2563eb" alt="Version"></a>
<a href="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/bauen.yml"><img src="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/bauen.yml/badge.svg?branch=main" alt="Build"></a>
<img src="https://img.shields.io/badge/Windows-11-2563eb" alt="Windows 11">
<a href="LICENSE"><img src="https://img.shields.io/github/license/mpotthar/motorized-laptop-display-control?color=2563eb" alt="MIT"></a>

**[Download](../../releases/latest)** · [Deutsch](README.md)

</div>

The user interface is in German.

## Features

<img src="docs/bilder/drehung.svg" align="right" width="250" alt="Animation: the display rotates, seen from above">

- **Rotate and tilt** with live angles
- **Quick panel** at the taskbar
- **Favorites** for up to six positions
- **Global hotkeys**, freely assignable
- **Modes** laptop, tablet and share
- **Protection** by motor lock and angle limits, optionally automatic after a blockage
- **Adjustable** center, rotation step and opening angle
- **Themes** light, dark and high contrast, in your accent color

<br clear="right">

## Installation

1. Download [Display.zip](../../releases/latest) and open it.
2. Run `Display.exe` in the **Display** folder. It is not code-signed, so Windows may show a warning. The checksum is in `SHA256.txt`.
3. Click **Installieren**.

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
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/favoriten-dunkel.png"><img src="docs/bilder/favoriten-hell.png" width="420" alt="Favorites page"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/schutz-dunkel.png"><img src="docs/bilder/schutz-hell.png" width="420" alt="Protection page"></picture> |
| **Hotkeys** | **Quick panel** |
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/tasten-dunkel.png"><img src="docs/bilder/tasten-hell.png" width="420" alt="Hotkeys page"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/schnellfenster-dunkel.png"><img src="docs/bilder/schnellfenster-hell.png" width="260" alt="Quick panel"></picture> |

## Build

C# and WPF without third-party libraries, built with the compiler included in Windows 11:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Testen.ps1
```

`Display.exe --demo` runs without a device.

## License

[MIT](LICENSE). Unofficial project, not affiliated with Lenovo. Lenovo and ThinkBook are trademarks of their owners.
