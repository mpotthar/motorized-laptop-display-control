<div align="center">

# Motorized Laptop Display Control

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/titel-dunkel.png"><img src="docs/bilder/titel-hell.png" width="100%" alt="App-Symbol, Hauptfenster und Schnellfenster"></picture>

Windows-App zum Drehen, Auf- und Zuklappen des motorisierten Displays<br>im **Lenovo ThinkBook Plus G7 Auto Twist**

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="https://img.shields.io/github/v/release/mpotthar/motorized-laptop-display-control?label=Version&color=2563eb" alt="Version"></a>
<a href="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/bauen.yml"><img src="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/bauen.yml/badge.svg?branch=main" alt="Build"></a>
<img src="https://img.shields.io/badge/Windows-11-2563eb" alt="Windows 11">
<a href="LICENSE"><img src="https://img.shields.io/github/license/mpotthar/motorized-laptop-display-control?color=2563eb" alt="MIT"></a>

**[Herunterladen](../../releases/latest)** · [Anleitung](docs/anleitung.md) · [Hilfe](docs/hilfe.md) · [Datenschutz](docs/datenschutz.md) · [English](README.en.md)

</div>

## Funktionen

<img src="docs/bilder/drehung.svg" align="right" width="250" alt="Animation: Das Display dreht sich, von oben gesehen">

- **Drehen und Klappen** mit Live-Anzeige der Winkel
- **Schnellfenster** direkt an der Taskleiste
- **Favoriten** für bis zu sechs Stellungen
- **Tastenkürzel**, frei belegbar und überall in Windows
- **Modi** Laptop, Tablet und Share
- **Schutz** durch Motorsperre und Winkelgrenzen, auf Wunsch automatisch nach einer Blockade
- **Anpassbar**: Mitte, Drehschritt und Aufklappwinkel
- **Design** hell, dunkel oder mit hohem Kontrast, in deiner Akzentfarbe

<br clear="right">

## Installation

1. [Display.zip](../../releases/latest) herunterladen und öffnen.
2. `Display.exe` im Ordner **Display** starten. [Windows warnt vor der Datei?](docs/hilfe.md#windows-warnt-vor-der-datei)
3. **Installieren** klicken.

> [!WARNING]
> Vor dem Bewegen Platz um das Display schaffen. Einen Not-Halt gibt es nicht.

| Voraussetzung | |
|---|---|
| Gerät | ThinkBook Plus G7 Auto Twist (Typ 22A9), getestet mit Scharnier-Firmware V24 |
| System | Windows 11 |
| Rechte | normales Benutzerkonto |
| Internet | nicht nötig, die App baut keine Verbindung auf |

## Einblicke

| Favoriten | Schutz |
|:---:|:---:|
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/favoriten-dunkel.png"><img src="docs/bilder/favoriten-hell.png" width="420" alt="Seite Favoriten"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/schutz-dunkel.png"><img src="docs/bilder/schutz-hell.png" width="420" alt="Seite Schutz"></picture> |
| **Tastenkürzel** | **Schnellfenster** |
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/tasten-dunkel.png"><img src="docs/bilder/tasten-hell.png" width="420" alt="Seite Tastenkürzel"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/bilder/schnellfenster-dunkel.png"><img src="docs/bilder/schnellfenster-hell.png" width="260" alt="Schnellfenster"></picture> |

## Standard-Tastenkürzel

| Kürzel | Aktion |
|---|---|
| <kbd>Strg</kbd> + <kbd>Alt</kbd> + <kbd>←</kbd> / <kbd>→</kbd> | Drehen |
| <kbd>Strg</kbd> + <kbd>Alt</kbd> + <kbd>Pos1</kbd> | Zur Mitte |
| <kbd>Strg</kbd> + <kbd>Alt</kbd> + <kbd>L</kbd> / <kbd>T</kbd> / <kbd>S</kbd> | Laptop / Tablet / Share |

## Entwicklung

C# und WPF, ohne fremde Bibliotheken. Gebaut wird mit dem Compiler, der in Windows 11 enthalten ist:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
```

[Mitentwickeln](CONTRIBUTING.md) · [Änderungen](CHANGELOG.md) · [Sicherheit](SECURITY.md)

## Lizenz

[MIT](LICENSE). Inoffizielles Projekt, nicht mit Lenovo verbunden. Lenovo und ThinkBook sind Marken ihrer Inhaber.
