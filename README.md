<div align="center">

# Motorized Laptop Display Control

<img src="docs/images/en/hero.png" width="100%" alt="Motorized Laptop Display Control: app to rotate the screen of the Lenovo ThinkBook Plus G7 Auto Twist">

Windows app to rotate, open and close the motorized display<br>of the **Lenovo ThinkBook Plus Gen 7 Auto Twist** (G7, type 22A9)

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="https://img.shields.io/github/v/release/mpotthar/motorized-laptop-display-control?label=Version&color=2563eb" alt="Version"></a>
<a href="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/build.yml"><img src="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/build.yml/badge.svg?branch=main" alt="Build"></a>
<img src="https://img.shields.io/badge/Windows-11-2563eb" alt="Windows 11">
<a href="LICENSE"><img src="https://img.shields.io/github/license/mpotthar/motorized-laptop-display-control?color=2563eb" alt="MIT"></a>

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="docs/images/en/download.svg" width="290" alt="Download for Windows 11"></a>

[Guide](docs/guide.md) · [Help](docs/help.md) · [Privacy](docs/privacy.md) · [Website](https://mpotthar.github.io/motorized-laptop-display-control/) · [Deutsch](README.de.md)

</div>

Free, open-source app to control the hinge motor yourself: rotate, open and close the screen by click, hotkey or saved position, no voice command needed. The app follows your Windows language (English or German).

## Features

<div align="center">
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/rotate-dark.svg"><img src="docs/images/en/features/rotate-light.svg" width="204" alt="Rotate and tilt: with live angles"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/quick-panel-dark.svg"><img src="docs/images/en/features/quick-panel-light.svg" width="204" alt="Quick panel: right at the taskbar"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/favorites-dark.svg"><img src="docs/images/en/features/favorites-light.svg" width="204" alt="Favorites: for up to six positions"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/hotkeys-dark.svg"><img src="docs/images/en/features/hotkeys-light.svg" width="204" alt="Global hotkeys: freely assignable"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/modes-dark.svg"><img src="docs/images/en/features/modes-light.svg" width="204" alt="Modes: laptop, tablet and share"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/protection-dark.svg"><img src="docs/images/en/features/protection-light.svg" width="204" alt="Protection: angle limits and motor lock"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/adjust-dark.svg"><img src="docs/images/en/features/adjust-light.svg" width="204" alt="Adjustable: center, rotation step, opening angle"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/features/design-dark.svg"><img src="docs/images/en/features/design-light.svg" width="204" alt="Themes: light, dark or high contrast"></picture>
</div>

<div align="center">

<img src="docs/images/en/demo.png" width="720" alt="Animation: the app rotates the display to saved positions, share mode and back">

</div>

## Movement

<img src="docs/images/rotation.svg" align="right" width="230" alt="Animation: the display rotates, seen from above">

The display rotates up to 180° to the left and 90° to the right. Both limits can be set lower.

- **Laptop** turns the display towards you.
- **Share** turns it to the person opposite.
- **Tablet** turns it around and lays it flat on the device. The only way back is **Laptop**, everything else is locked until then.

If the device reports a blockage, the app locks the motor until you release it.

<br clear="right">

## Installation

1. Download [Display.zip](../../releases/latest) and open it.
2. Run `Display.exe` in the **Display** folder. [Windows warns about the file?](docs/help.md#windows-warns-about-the-file)
3. Click **Install**.

> [!WARNING]
> Clear the space around the display before moving it. The device stops when it is blocked, but do not rely on it. The app cannot stop a movement in progress.

| Requirement | |
|---|---|
| Device | ThinkBook Plus G7 Auto Twist (type 22A9), tested with hinge firmware V24 |
| System | Windows 11 |
| Permissions | standard user account |
| Internet | not needed, the app makes no connections |

## Screenshots

| Favorites | Protection |
|:---:|:---:|
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/favorites-dark.png"><img src="docs/images/en/favorites-light.png" width="420" alt="Favorites page"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/protection-dark.png"><img src="docs/images/en/protection-light.png" width="420" alt="Protection page"></picture> |
| **Hotkeys** | **Quick panel** |
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/hotkeys-dark.png"><img src="docs/images/en/hotkeys-light.png" width="420" alt="Hotkeys page"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/en/quick-panel-dark.png"><img src="docs/images/en/quick-panel-light.png" width="420" alt="Quick panel"></picture> |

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

- [Windows warns about the file](docs/help.md#windows-warns-about-the-file)
- [What a message means](docs/help.md#messages)
- [Tablet or share does not work](docs/guide.md#tablet-and-share)
- [Report a bug or suggest an idea](../../issues/new/choose)

## Build

C# and WPF without third-party libraries, built with the compiler included in Windows 11:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Test.ps1
```

`Display.exe --demo` runs without a device.

[Contributing](CONTRIBUTING.md) · [Device protocol](docs/device-protocol.md) · [Changelog](CHANGELOG.md) · [Security](SECURITY.md)

## License and liability

The software is provided free of charge and “as is”, without warranty of any kind. Use is at your own risk. Liability for damages, in particular to the device, its motor, hinge and display, and for loss of data is excluded to the maximum extent permitted by law. The [MIT License](LICENSE) is authoritative.

Unofficial project, not affiliated with Lenovo. Lenovo and ThinkBook are trademarks of their owners.
