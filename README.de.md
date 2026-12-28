<div align="center">

# Motorized Laptop Display Control

<img src="docs/images/de/hero.png" width="100%" alt="Motorized Laptop Display Control: App zum Drehen des Displays im Lenovo ThinkBook Plus G7 Auto Twist">

Windows-App zum Drehen, Auf- und Zuklappen des motorisierten Displays<br>im **Lenovo ThinkBook Plus Gen 7 Auto Twist** (G7, Typ 22A9)

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="https://img.shields.io/github/v/release/mpotthar/motorized-laptop-display-control?label=Version&color=2563eb" alt="Version"></a>
<a href="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/build.yml"><img src="https://github.com/mpotthar/motorized-laptop-display-control/actions/workflows/build.yml/badge.svg?branch=main" alt="Build"></a>
<img src="https://img.shields.io/badge/Windows-11-2563eb" alt="Windows 11">
<a href="LICENSE"><img src="https://img.shields.io/github/license/mpotthar/motorized-laptop-display-control?color=2563eb" alt="MIT"></a>

<a href="https://github.com/mpotthar/motorized-laptop-display-control/releases/latest"><img src="docs/images/de/download.svg" width="290" alt="Für Windows 11 herunterladen"></a>

[Anleitung](docs/de/guide.md) · [Hilfe](docs/de/help.md) · [Datenschutz](docs/de/privacy.md) · [Webseite](https://mpotthar.github.io/motorized-laptop-display-control/de/) · [English](README.md)

</div>

Kostenlose Open-Source-App, mit der du den Motor im Scharnier selbst steuerst: Bildschirm drehen, auf- und zuklappen per Klick, Tastenkürzel oder Favorit, ganz ohne Sprachbefehl. Oberfläche auf Deutsch und Englisch.

## Funktionen

<div align="center">
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/rotate-dark.svg"><img src="docs/images/de/features/rotate-light.svg" width="204" alt="Drehen und Klappen: mit Live-Anzeige der Winkel"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/quick-panel-dark.svg"><img src="docs/images/de/features/quick-panel-light.svg" width="204" alt="Schnellfenster: direkt an der Taskleiste"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/favorites-dark.svg"><img src="docs/images/de/features/favorites-light.svg" width="204" alt="Favoriten: für bis zu sechs Stellungen"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/hotkeys-dark.svg"><img src="docs/images/de/features/hotkeys-light.svg" width="204" alt="Tastenkürzel: frei belegbar, überall in Windows"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/modes-dark.svg"><img src="docs/images/de/features/modes-light.svg" width="204" alt="Modi: Laptop, Tablet und Share"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/protection-dark.svg"><img src="docs/images/de/features/protection-light.svg" width="204" alt="Schutz: Winkelgrenzen und Motorsperre"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/adjust-dark.svg"><img src="docs/images/de/features/adjust-light.svg" width="204" alt="Anpassbar: Mitte, Drehschritt, Aufklappwinkel"></picture>
<picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/features/design-dark.svg"><img src="docs/images/de/features/design-light.svg" width="204" alt="Design: hell, dunkel oder hoher Kontrast"></picture>
</div>

<div align="center">

<img src="docs/images/de/demo.png" width="720" alt="Animation: Die App dreht das Display zu Favoriten, in den Share-Modus und zurück">

</div>

## Bewegung

<img src="docs/images/rotation.svg" align="right" width="230" alt="Animation: Das Display dreht sich, von oben gesehen">

Das Display dreht bis zu 180° nach links und 90° nach rechts. Beide Grenzen lassen sich enger stellen.

- **Laptop** richtet das Display zu dir aus.
- **Share** dreht es zum Gegenüber.
- **Tablet** dreht es um und legt es flach auf das Gerät. Zurück geht es nur über **Laptop**, alles andere ist so lange gesperrt.

Meldet das Gerät eine Blockade, sperrt die App den Motor, bis du ihn wieder freigibst.

<br clear="right">

## Installation

1. [Display.zip](../../releases/latest) herunterladen und öffnen.
2. `Display.exe` im Ordner **Display** starten. [Windows warnt vor der Datei?](docs/de/help.md#windows-warnt-vor-der-datei)
3. **Installieren** klicken.

> [!WARNING]
> Vor dem Bewegen Platz um das Display schaffen. Bei einer Blockade hält das Gerät an, verlass dich aber nicht darauf. Eine laufende Bewegung lässt sich per App nicht stoppen.

| Voraussetzung | |
|---|---|
| Gerät | ThinkBook Plus G7 Auto Twist (Typ 22A9), getestet mit Scharnier-Firmware V24 |
| System | Windows 11 |
| Rechte | normales Benutzerkonto |
| Internet | nicht nötig, die App baut keine Verbindung auf |

## Einblicke

| Favoriten | Schutz |
|:---:|:---:|
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/favorites-dark.png"><img src="docs/images/de/favorites-light.png" width="420" alt="Seite Favoriten"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/protection-dark.png"><img src="docs/images/de/protection-light.png" width="420" alt="Seite Schutz"></picture> |
| **Tastenkürzel** | **Schnellfenster** |
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/hotkeys-dark.png"><img src="docs/images/de/hotkeys-light.png" width="420" alt="Seite Tastenkürzel"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/de/quick-panel-dark.png"><img src="docs/images/de/quick-panel-light.png" width="420" alt="Schnellfenster"></picture> |

## Standard-Tastenkürzel

| Kürzel | Aktion |
|---|---|
| <kbd>Strg</kbd> + <kbd>Alt</kbd> + <kbd>←</kbd> / <kbd>→</kbd> | Drehen |
| <kbd>Strg</kbd> + <kbd>Alt</kbd> + <kbd>Pos1</kbd> | Zur Mitte |
| <kbd>Strg</kbd> + <kbd>Alt</kbd> + <kbd>L</kbd> / <kbd>T</kbd> / <kbd>S</kbd> | Laptop / Tablet / Share |

## Fragen und Probleme

**Läuft die App auf anderen Notebooks?** Nein, nur auf dem ThinkBook Plus G7 Auto Twist. Ansehen geht auf jedem PC mit Windows 11 über `Display.exe --demo`.

**Wie steuere ich den Motor im ThinkBook Plus Gen 7 Auto Twist?** App installieren, dann im Fenster, über das Symbol neben der Uhr oder per Tastenkürzel den Winkel wählen.

**Lässt sich der Bildschirm ohne Sprachbefehl drehen?** Ja, mit Maus, Touch oder Tastatur.

**Das Display dreht sich nicht?** Meist ist der Motor gesperrt oder der Deckel zu wenig oder zu weit offen. Die App zeigt den Grund an.

- [Windows warnt vor der Datei](docs/de/help.md#windows-warnt-vor-der-datei)
- [Was eine Meldung bedeutet](docs/de/help.md#meldungen)
- [Tablet oder Share geht nicht](docs/de/guide.md#tablet-und-share)
- [Fehler melden oder Idee vorschlagen](../../issues/new/choose)

## Entwicklung

C# und WPF, ohne fremde Bibliotheken. Gebaut wird mit dem Compiler, der in Windows 11 enthalten ist:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build.ps1
```

[Mitentwickeln](CONTRIBUTING.md) · [Änderungen](CHANGELOG.md) · [Sicherheit](SECURITY.md) (auf Englisch)

## Lizenz und Haftung

Die Bereitstellung erfolgt unentgeltlich im vorliegenden Zustand („as is“) unter Ausschluss jeglicher Gewährleistung und Garantie. Die Nutzung erfolgt auf eigene Gefahr. Die Haftung für Schäden, insbesondere am Gerät, an Motor, Scharnier und Display, sowie für Datenverlust ist ausgeschlossen, soweit gesetzlich zulässig. Maßgeblich ist der Text der [MIT-Lizenz](LICENSE).

Inoffizielles Projekt, nicht mit Lenovo verbunden. Lenovo und ThinkBook sind Marken ihrer Inhaber.
