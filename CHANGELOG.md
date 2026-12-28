# Changelog

## 2.1.0

- Language selection: user interface in English and German, by default the same as Windows
- Optimized movements: "Share" and "Tablet" only start after "Laptop" has raised a display lying flat, and the app reports when a rotation does not reach its target within 25 seconds
- Refactoring: code, file names and command line in English. Existing settings, favorites, hotkeys and the motor lock are taken over automatically. Custom shortcuts with the old German commands keep working
- Documentation in English and German, new: [device protocol](docs/device-protocol.md)

## 2.0.4

- Added a note on liability under "About and license"

## 2.0.3

- Fixed: from tablet mode the app rotated straight to a favorite or angle and the display hit the device. Rotating now requires "Laptop" to raise the display first

## 2.0.2

- Fixed: when the device itself reported a blockage, the motor was not locked and the command was repeated once. The app now stops at once and locks the motor
- Message for a blockage: "Blocked at …" instead of "Movement refused by the device"
- Quick panel matched to the quick settings of Windows 11 in color, spacing and layout

## 2.0.1

- Fixed: a click on the slider in the quick panel did not move the display
- Fixed: the quick panel moved across the taskbar when a message appeared
- Fixed: commands right after a movement got lost, they now wait for the pause to end
- New: the center can be shifted by up to 4°, the maximum angles are still respected
- The center is in the middle of the slider, "To center" is disabled there
- Shorter texts in the app, installation and guide

Movements with a shifted center have only been tested in demo mode so far.

## 2.0.0

- New design in the style of Windows 11: main window with a sidebar, quick panel like the quick settings
- Follows accent color, light and dark theme and high contrast, resizable window, sharp on every screen
- Usable with keyboard and accessibility tools
- New: hotkey for the quick panel, "Copy diagnostics" button, "About and license" page
- Safer: the motor lock survives crashes, a reset and a settings file that cannot be written. The download is a ZIP with its own folder so that no foreign files lie next to the app
- More economical: with no window open the app is completely idle
- Reconnects by itself after sleep mode
- License: MIT

## 1.1.0

- New: favorites, also with their own hotkey
- New: quick panel at the icon next to the clock
- New: adjustable opening angle
- New: installation by double-click, uninstall through Windows
- New: guide, help and privacy notes

## 1.0.0

- Rotation, modes and lid by app, hotkey and tray icon
- Protection features and motor lock
- Alternative way for tablet and share as a setting
