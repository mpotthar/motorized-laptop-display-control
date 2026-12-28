# Contributing

All you need is Windows 11. The compiler is part of the included .NET Framework 4.8 (C# 5).

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Test.ps1
```

`Build.ps1` creates `Display.exe`. `Test.ps1` checks safety rules, sequences, settings, user interface, the installation in a test folder and the links of the documentation, **without touching the motor**. From the source folder the app runs without installation.

Issues and pull requests are welcome in English and German. Code and comments are in English.

## Structure

| Path | Content |
|---|---|
| `src/Motor.cs` | talks to the device, see [device protocol](docs/device-protocol.md) |
| `src/Safety.cs` | decides whether and how far the display moves |
| `src/Controller.cs` | runs commands in the background and reports the state |
| `src/AppHost.cs` | holds windows, tray icon, menu and hotkeys together |
| `src/MainWindow*.cs`, `src/QuickPanel.cs` | the windows |
| `src/Language.cs`, `src/ui/German.txt` | languages |
| `src/Legacy.cs` | takes over settings from versions before 2.1 |
| `src/ui` | appearance (XAML) and legal notes |
| `scripts` | build, test, app icon and images |
| `docs` | guide, help, privacy, images and the website (`*.html`, add new pages to `sitemap.xml`), German versions in `docs/de` |

## Command line

| Call | Effect |
|---|---|
| `Display.exe --demo` | try the app without a device |
| `Display.exe --tray` | start hidden |
| `Display.exe left` | single command: `left`, `right`, `center`, `open`, `close`, `laptop`, `tablet`, `share`, `fav:1` to `fav:6` |
| `Display.exe status` | show the angles without moving anything |
| `Display.exe --preview folder [de]` | create images of all pages in both themes, with invented data |

## Add or change a text

1. Write the English text in the code as `Language.T("…")` or directly in the XAML.
2. Add the line `English = German` to `src/ui/German.txt`. The tests report missing and unused entries.

## Rules

- Every new movement goes through `Safety.Command` and gets a test in `scripts/Test.ps1`.
- Test on a real motor only with someone sitting next to it and enough space.
- No files or code from the manufacturer.
- No third-party icons, fonts or libraries without a suitable license and a note in `src/ui/Legal.en.txt` and `src/ui/Legal.de.txt`.
- No personal data in code, images or commits. Create images only with `scripts\Images.ps1` and `scripts\Animation.ps1`.
- Contributions are licensed under the [MIT License](LICENSE).

## Publish a new version

1. Change the number in `src/Version.cs`, `CHANGELOG.md` and `.github/ISSUE_TEMPLATE/bug.yml` and bring it to `main` with a pull request.
2. Create a tag, for example `git tag v2.1.0`, and push it: `git push origin v2.1.0`. With a suffix such as `v2.1.0-beta.1` it becomes a pre-release.
3. GitHub builds, tests and publishes `Display.zip` with its checksum automatically.
