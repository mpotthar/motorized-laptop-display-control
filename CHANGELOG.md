# Änderungsverlauf

## 2.1.0

- Sprachauswahl: Oberfläche auf Deutsch und Englisch, auf Wunsch wie in Windows
- Optimierungen am Bewegungsablauf: „Share“ und „Tablet“ starten erst, wenn „Laptop“ ein flach liegendes Display aufgerichtet hat, und die App meldet, wenn eine Drehung ihr Ziel nach 25 Sekunden nicht erreicht
- Doku erweitert: [Geräteprotokoll](docs/device-protocol.md) und [Mitentwickeln auf Englisch](CONTRIBUTING.en.md)
- Refactoring: Texte an einer Stelle gebündelt, Tests für Übersetzung und Zielprüfung ergänzt

## 2.0.4

- Haftungshinweis unter „Info und Lizenz“ ergänzt

## 2.0.3

- Behoben: Aus dem Tablet-Modus drehte die App direkt zu einem Favoriten oder Winkel, dabei stieß das Display an. Drehen geht jetzt erst, wenn „Laptop“ das Display aufgerichtet hat

## 2.0.2

- Behoben: Meldete das Gerät selbst eine Blockade, wurde der Motor nicht gesperrt und der Drehbefehl einmal wiederholt. Jetzt stoppt die App sofort und sperrt den Motor
- Meldung bei einer Blockade: „Blockiert bei …“ statt „Bewegung vom Gerät abgelehnt“
- Schnellfenster in Farbe, Abständen und Aufteilung an die Schnelleinstellungen von Windows 11 angeglichen

## 2.0.1

- Behoben: Ein Klick auf den Regler im Schnellfenster bewegte das Display nicht
- Behoben: Das Schnellfenster wanderte über die Taskleiste, wenn eine Meldung erschien
- Behoben: Befehle direkt nach einer Bewegung gingen verloren, jetzt warten sie die Pause ab
- Neu: Mitte um bis zu 4° anpassbar, die Höchstwinkel bleiben eingehalten
- Die Mitte liegt auf dem Regler in der Mitte, „Zur Mitte“ ist dort deaktiviert
- Texte in App, Installation und Anleitung gekürzt

Bewegungen mit angepasster Mitte sind bisher nur im Demo-Modus getestet.

## 2.0.0

- Neu gestaltet im Stil von Windows 11: Hauptfenster mit Seitenleiste, Schnellfenster wie die Schnelleinstellungen
- Folgt Akzentfarbe, hellem und dunklem Design und hohem Kontrast, Fenstergröße frei wählbar, scharf auf jedem Bildschirm
- Bedienbar mit Tastatur und Bedienungshilfen
- Neu: Kürzel für das Schnellfenster, Knopf „Diagnose kopieren“, Seite „Info und Lizenz“
- Sicherer: Die Motorsperre übersteht Abstürze, Zurücksetzen und eine nicht schreibbare Einstellungsdatei. Der Download ist ein ZIP mit eigenem Ordner, damit keine fremden Dateien neben der App liegen
- Sparsamer: Ist kein Fenster offen, ruht die App vollständig
- Verbindet sich nach dem Ruhezustand von selbst neu
- Lizenz: MIT

## 1.1.0

- Neu: Favoriten, auch mit eigenem Tastenkürzel
- Neu: Schnellfenster am Symbol neben der Uhr
- Neu: Aufklappwinkel einstellbar
- Neu: Installation per Doppelklick, Deinstallation über Windows
- Neu: Anleitung, Hilfe und Datenschutzhinweise

## 1.0.0

- Drehen, Modi und Deckel per App, Tastenkürzel und Infosymbol
- Schutzfunktionen und Motorsperre
- Ersatzweg für Tablet und Share als Einstellung
