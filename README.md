# Motorized Laptop Display Control

**Deutsch** · [English](README.en.md)

Windows-App, mit der du das motorisierte Display des **Lenovo ThinkBook Plus G7 Auto Twist** drehst, auf- und zuklappst: per Klick, Tastenkürzel oder über das Symbol neben der Uhr. Klein, schnell, ohne Sprachbefehle, ohne Konto und ohne Internetverbindung.

**[Herunterladen](../../releases)** · [Anleitung](docs/anleitung.md) · [Hilfe bei Problemen](docs/hilfe.md) · [Datenschutz](docs/datenschutz.md)

<img src="docs/bilder/steuerung-dunkel.png" width="720" alt="Hauptfenster im dunklen Design: Ring mit 15 Grad links, daneben Modi, Deckel, Motorsperre und Favoriten">

<img src="docs/bilder/schnellfenster-dunkel.png" width="300" alt="Schnellfenster im dunklen Design mit Kacheln, Regler und Favoriten"> <img src="docs/bilder/schnellfenster-hell.png" width="300" alt="Dasselbe Schnellfenster im hellen Design">

## In drei Schritten startklar

1. Auf der [Download-Seite](../../releases) **Display.zip** herunterladen und öffnen.
2. Im Ordner **Display** die **Display.exe** doppelklicken. Meldet sich Windows mit „Der Computer wurde durch Windows geschützt“, lies kurz [warum das passiert](docs/hilfe.md#windows-warnt-vor-der-datei).
3. **Installieren** klicken. Fertig: Die App liegt auf dem Desktop und im Startmenü.

Administratorrechte sind nicht nötig, und beim Installieren bewegt sich nichts.

## Was die App kann

- **Drehen und klappen** per Knopf, Pfeiltasten oder durch Ziehen am Ring, mit Live-Anzeige der Winkel
- **Schnellfenster** am Symbol neben der Uhr
- **Favoriten:** bis zu sechs Stellungen merken und mit einem Klick wieder anfahren
- **Tastenkürzel** frei belegbar, auch für Favoriten
- **Aufklappwinkel** und **Drehschritt** einstellbar
- **Schutz:** Motorsperre, Winkelgrenzen, Pause zwischen Bewegungen, automatische Sperre nach einer Blockade
- Richtet sich nach hellem und dunklem Design, Akzentfarbe und hohem Kontrast

## Bitte beachten

> [!WARNING]
> Halte rund ums Display Platz frei, bevor du es bewegst. Einen Not-Halt gibt es nicht. Bist du nicht am Gerät, schalte die **Motorsperre** ein.

- Unterstützt wird nur das ThinkBook Plus G7 Auto Twist (Typ 22A9) mit Windows 11. Getestet wurde mit Scharnier-Firmware V24.
- **Tablet** und **Share** lehnt das Gerät manchmal ab. Dafür gibt es einen [Ersatzweg](docs/anleitung.md#tablet-und-share).
- Die Bewegungen stammen aus Version 1.1, mit der auch Favoriten am Gerät liefen. Die neue Oberfläche von 2.0 und der Ersatzweg sind am Gerät noch nicht getestet. Die Schutzregeln prüft ein automatischer Test ohne Motor.

## Für Entwickler

Bauen geht mit dem, was Windows 11 mitbringt. Mehr dazu unter [Mitentwickeln](CONTRIBUTING.md), Änderungen stehen im [Änderungsverlauf](CHANGELOG.md), Hinweise zu Lücken unter [Sicherheit](SECURITY.md).

## Lizenz und Rechtliches

[MIT-Lizenz](LICENSE), ohne Gewähr. Fremde Bestandteile sind nicht enthalten, Einzelheiten stehen in [Rechtliches](src/ui/Rechtliches.txt).

Inoffizielles Projekt, nicht von Lenovo und nicht mit Lenovo verbunden. Lenovo und ThinkBook sind Marken ihrer Inhaber und werden nur genannt, um das unterstützte Gerät zu beschreiben.
