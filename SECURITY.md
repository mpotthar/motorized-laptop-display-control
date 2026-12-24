# Sicherheit

Unterstützt wird die jeweils neueste Version.

## Eine Lücke melden

Bitte nicht als öffentliches Issue. Nutze **Security** → **Report a vulnerability** in diesem Repo. Fehlt der Knopf, erstelle ein Issue ohne Einzelheiten und bitte um einen vertraulichen Kontakt.

Hilfreich sind Version, Schritte zum Nachstellen und die mögliche Folge. Lass Namen, Seriennummern und Pfade mit deinem Benutzernamen weg.

## Wie die App geschützt ist

- Sie läuft mit normalen Benutzerrechten, baut keine Netzwerkverbindung auf und öffnet keine Ports.
- Eigene Aufrufe von Windows-Bibliotheken gehen nur in den Systemordner. Das ZIP hat einen eigenen Ordner, damit beim ersten Start keine fremden Dateien neben der App liegen.
- Lässt sich die Einstellungsdatei nicht lesen, bleibt der Motor gesperrt.
- Jede Bewegung geht durch dieselben Schutzregeln (`src/Schutz.cs`).
- Es gibt keine fremden Bibliotheken. GitHub baut die Releases aus dem Quelltext, die eingesetzten Actions sind auf feste Stände gesetzt.

## Was sie nicht leisten kann

- Programme, die unter deinem Benutzer laufen, können Einstellungen ändern und den Motor auch ohne diese App ansprechen.
- Die Datei ist nicht digital signiert. Vergleiche die Prüfsumme aus dem Release.
- Einen Not-Halt bietet das Gerät nicht an.
