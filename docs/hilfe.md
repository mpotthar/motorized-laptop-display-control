# Hilfe bei Problemen

[← Zur Startseite](../README.md)

## Windows warnt vor der Datei

Die App hat keine gekaufte digitale Signatur, deshalb kennt Windows sie nicht. Lade sie nur von der Release-Seite dieses Repos. Dort steht auch die Prüfsumme, mit der du die Datei vergleichen kannst:

```powershell
Get-FileHash .\Display.zip
```

Stimmt der Wert mit `SHA256.txt` überein, ist es die unveränderte Datei. Starten kannst du sie dann über **Weitere Informationen** → **Trotzdem ausführen**. Bist du unsicher, starte sie nicht.

## Meldungen der App

| Meldung | Was tun |
|---|---|
| Der Motor ist gesperrt | **Entsperren** klicken, wenn ums Display Platz ist |
| … ist stehen geblieben | Nachsehen, ob etwas im Weg ist, danach entsperren |
| Code 5 | Das Gerät führt den Modus gerade nicht aus. Siehe [Tablet und Share](anleitung.md#tablet-und-share) |
| Fehler 2/2 | Das Gerät lehnt die Bewegung ab. Deckel auf etwa 110° stellen und noch einmal versuchen |
| Der Deckel ist nur … offen | Deckel weiter öffnen |
| Motorsteuerung nicht gefunden | Das Notebook wird nicht unterstützt, oder das Gerät ist gerade nicht erreichbar. Notebook neu starten |

## Tastenkürzel reagieren nicht

- Läuft die App? Ihr Symbol muss neben der Uhr oder hinter dem Pfeil **^** zu sehen sein.
- Steht auf der Seite **Tastenkürzel** ein **(belegt)** neben dem Kürzel? Dann nutzt es ein anderes Programm. Nimm eine andere Kombination.

## Es hilft alles nichts

Erstelle unter [Issues](../../../issues/new/choose) eine Fehlermeldung. **Info und Lizenz** → **Diagnose kopieren** liefert die passenden Angaben. Lies vorher, [was du nicht hochladen solltest](datenschutz.md#wenn-du-einen-fehler-meldest).
