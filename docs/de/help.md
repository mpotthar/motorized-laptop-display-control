# <img src="../images/app-icon.png" width="32" alt=""> Hilfe zum motorisierten Display

[Startseite](../../README.de.md) · [Anleitung](guide.md) · **Hilfe** · [Datenschutz](privacy.md) · [English](../help.md)

## Windows warnt vor der Datei

Die App ist nicht digital signiert. Prüfsumme vergleichen:

```powershell
Get-FileHash .\Display.zip
```

Stimmt sie mit `SHA256.txt` aus dem Release überein: **Weitere Informationen** → **Trotzdem ausführen**.

## Meldungen

| Meldung | Lösung |
|---|---|
| Motor gesperrt | **Entsperren** |
| Blockiert bei … | Hindernis entfernen, dann entsperren |
| … gerade nicht möglich (Code 5) | [Tablet und Share](guide.md#tablet-und-share) |
| Bewegung vom Gerät abgelehnt (Fehler 2/2) | Deckel auf etwa 110° stellen, erneut versuchen |
| Deckel nur … offen | Deckel weiter öffnen |
| Deckel zu weit offen | **Laptop** wählen, danach drehen |
| Ziel nach 25 Sekunden nicht erreicht | Prüfen, ob etwas im Weg ist, dann erneut versuchen |
| Motorsteuerung nicht gefunden | Notebook neu starten. Unterstützt wird nur das ThinkBook Plus G7 Auto Twist |

## Tastenkürzel reagieren nicht

- Die App muss laufen (Symbol neben der Uhr).
- **(belegt)** heißt: Ein anderes Programm nutzt die Kombination.

## Fehler melden

[Issue erstellen](../../../../issues/new/choose) und die Angaben aus **Info und Lizenz** → **Diagnose kopieren** einfügen.
