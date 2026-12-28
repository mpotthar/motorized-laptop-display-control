# Contributing

[Deutsch](CONTRIBUTING.md)

All you need is Windows 11. The compiler is part of the included .NET Framework 4.8 (C# 5).

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Testen.ps1
```

`Bauen.ps1` builds `Display.exe`. `Testen.ps1` runs all tests **without touching the motor**. From the source folder the app runs without installation, `Display.exe --demo` runs without a device.

Issues, pull requests and comments in English are welcome.

## Structure

| Path | Content |
|---|---|
| `src/Motor.cs` | talks to the device, see [device protocol](docs/device-protocol.md) |
| `src/Schutz.cs` | decides whether and how far the display moves |
| `src/Steuerung.cs` | runs commands in the background and reports the state |
| `src/Anwendung.cs` | windows, tray icon, menu and hotkeys |
| `src/Hauptfenster*.cs`, `src/Schnellfenster.cs` | main window and quick panel |
| `src/Sprache.cs`, `src/ui/Englisch.txt` | languages |
| `src/ui` | appearance (XAML) and legal notes |
| `scripts` | build, test, app icon and images |
| `docs` | documentation and website |

## Words in the code

Names in the code are German. The most common ones:

| German | English | German | English |
|---|---|---|---|
| Motor | motor | Meldung | message |
| Schutz | protection | Fehler | error |
| Steuerung | control | Sperre, gesperrt | lock, locked |
| Drehen, Winkel | rotate, angle | Blockade | blockage |
| Deckel | lid | Grenze | limit |
| Links, Rechts, Mitte | left, right, center | Ziel | target |
| Auf, Zu | open, close | Ablauf | sequence |
| Favorit | saved position | Ersatzweg | alternative way |
| Taste | key, hotkey | Knopf, Schalter, Regler | button, switch, slider |
| Einst (Einstellung) | setting | Zeigen, Setze, Lies | show, set, read |
| Pruefung | test helper | Vorschau | image export |

## Add or change a text

1. Write the German text in the code as `Sprache.T("…")` or directly in the XAML.
2. Add the line `German = English` to `src/ui/Englisch.txt`. The tests report missing and unused entries.

## Rules

- Every new movement goes through `Schutz.Befehl` and gets a test in `scripts/Testen.ps1`.
- Test on a real motor only with someone sitting next to it and enough space.
- No files or code from the manufacturer.
- No third-party icons, fonts or libraries without a suitable license and a note in `src/ui/Rechtliches.txt`.
- No personal data in code, images or commits.
- Contributions are licensed under the [MIT License](LICENSE).
