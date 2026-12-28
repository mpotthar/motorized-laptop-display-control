# Mitentwickeln

[English](CONTRIBUTING.en.md)

Gebraucht wird nur Windows 11. Der Compiler gehört zum mitgelieferten .NET Framework 4.8 (C# 5).

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Bauen.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Testen.ps1
```

`Bauen.ps1` erzeugt `Display.exe`. `Testen.ps1` prüft Schutzregeln, Abläufe, Einstellungen, Oberfläche, die Installation in einem Testordner und die Links der Doku, **ohne den Motor anzusprechen**. Aus dem Quellordner läuft die App ohne Installation.

## Aufbau

| Ort | Inhalt |
|---|---|
| `src/Motor.cs` | spricht mit dem Gerät, siehe [Geräteprotokoll](docs/device-protocol.md) (englisch) |
| `src/Schutz.cs` | entscheidet, ob und wie weit bewegt wird |
| `src/Steuerung.cs` | führt Befehle im Hintergrund aus und meldet den Zustand |
| `src/Anwendung.cs` | hält Fenster, Symbol, Menü und Tastenkürzel zusammen |
| `src/Hauptfenster*.cs`, `src/Schnellfenster.cs` | die Fenster |
| `src/Sprache.cs`, `src/ui/Englisch.txt` | Sprachen. Neue Texte als `Sprache.T("…")` schreiben und in `Englisch.txt` ergänzen |
| `src/ui` | Aussehen (XAML) und rechtliche Hinweise |
| `scripts` | Bauen, Testen, App-Symbol und Bilder erzeugen |
| `docs` | Anleitung, Hilfe, Datenschutz, Bilder und die Webseite (`*.html`, neue Seiten auch in `sitemap.xml` eintragen) |

## Aufrufe

| Aufruf | Wirkung |
|---|---|
| `Display.exe --demo` | App ohne Gerät ausprobieren |
| `Display.exe --tray` | versteckt starten |
| `Display.exe links` | einzelner Befehl: `links`, `rechts`, `mitte`, `auf`, `zu`, `laptop`, `tablet`, `share`, `fav:1` bis `fav:6` |
| `Display.exe status` | Winkel anzeigen, ohne etwas zu bewegen |
| `Display.exe --vorschau Ordner [en]` | Bilder aller Seiten in beiden Designs erzeugen, mit erfundenen Daten |

## Regeln

- Neue Bewegungen immer durch `Schutz.Befehl` führen und in `scripts/Testen.ps1` abdecken.
- Am echten Motor nur testen, wenn jemand danebensitzt und Platz ist.
- Keine Dateien oder Codeteile des Herstellers einchecken.
- Keine fremden Symbole, Schriften oder Bibliotheken ohne passende Lizenz und Hinweis in `src/ui/Rechtliches.txt`.
- Keine persönlichen Daten in Code, Bildern oder Commits. Bilder nur mit `scripts\Bilder.ps1` und `scripts\Animation.ps1` erzeugen.
- Beiträge stehen unter der [MIT-Lizenz](LICENSE).

## Neue Version veröffentlichen

1. Nummer in `src/Version.cs`, `CHANGELOG.md` und `.github/ISSUE_TEMPLATE/fehler.yml` anpassen und per Pull-Request auf `main` bringen.
2. Tag setzen, zum Beispiel `git tag v2.1.0`, und hochladen: `git push origin v2.1.0`. Mit Zusatz, etwa `v2.1.0-beta.1`, wird es eine Vorabversion.
3. GitHub baut, testet und veröffentlicht `Display.zip` mit Prüfsumme automatisch.
