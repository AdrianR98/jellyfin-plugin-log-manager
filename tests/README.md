# Tests and historical test plans

Current release: **28 tests per target** for 10.11.11/net9 and 12.4.0/net10. Use [the dual-platform commands](../docs/development.md). Focused M2 CLI scenarios: `scripts/verify-ui-m2-lifecycle.js`, `verify-ui-m2-snapshot.js`, `verify-ui-m2-stale.js` and `verify-ui-review.js`; see [review evidence](../docs/m2-review.md). The M1 procedures below are historical: `verify-ui.js` still targets the removed Reload control and is not the current dashboard check. Diagnostic Sessions/anonymization remain future work.

## Historical M1 procedures

M1 besitzt 26 ausführbare xUnit-Fälle unter `Jellyfin.Plugin.LogManager.Tests`: `dotnet test -c Release`. Kleine synthetische Dateien werden in temporären Verzeichnissen erzeugt. Kein zusätzlicher UI-Test-Runner und keine CI. Die folgende Matrix umfasst außerdem vorbereitete M2/M3-Fälle, die ausdrücklich noch nicht implementiert sind.

Laufzeit: `python scripts/verify-runtime.py start --server <eigene entpackte Jellyfin-10.11.11-Binaries>`, danach `api`, optional `deploy`, am Ende `stop`. Ein eigener Daten-/Konfigurationspfad, Loopback-Port 18983 und Basispfad `/jlm-lab` werden verwendet. Bestehende Serverdaten niemals als Argument übergeben. Alle Zugangsdaten, Originalantworten und Logs bleiben unter ignoriertem `.local/` bzw. `work/`.

Browser: Playwright CLI, eigene Session und Browser-Konfiguration mit Hostauflösung `jlm.test → 127.0.0.1`. Das ermöglicht eine tatsächlich unsichere HTTP-Origin statt des vom Browser besonders behandelten localhost. Nach nativem Login `scripts/verify-ui.js` ausführen. `verify-streaming.py` erzeugt eigene 128-/16-MiB-Testdateien; danach prüft `verify-ui-limits.js` Limits und echten Abbruch eines gedrosselten Downloads. Große Fixtures vor erneutem Haupt-UI-Szenario gezielt entfernen. `catalog` installiert aus dem öffentlichen Manifest und startet ausschließlich die eigene Instanz neu.

Vor der öffentlichen Katalogprüfung die manuell vorinstallierte eigene Plugin-Kopie aus der gestoppten Testinstanz in deren privates Backup verschieben; eine frische Installation ohne bereits geladenes Plugin nachweisen. Keine Produktivdaten und kein produktiver Neustart.

Diagnostic Sessions, zeilenbezogene Zeitfenster und Anonymisierung bleiben spätere Prüffälle. M1 prüft vollständigen bytegleichen Rohdateiexport, einschließlich mehrzeiliger Meldungen und aller Level, und Metadaten-Zeitfilter im echten UI.

| Fall | Vorbereitung | Erwartung |
|---|---|---|
| Adminzugriff | anonym / normaler Nutzer / Admin | Native 401 bzw. 403; nur aktueller Admin darf Daten, Exporte und Sessions abrufen |
| Auswahl | 0, 1, 7, 25 Dateien, gleiche Änderungszeit | Alle/Keine/Letzte 5/10/20 deterministisch; Filterwechsel erhält ausgewählte Referenzen und erklärt versteckte Auswahl |
| Dateisicherheit | `../`, kodiert/doppelt kodiert, UNC, Laufwerk, Separatoren, Symlink/Reparse-Ziel außerhalb, Namenskollision | Kein Zugriff außerhalb der Allowlist; keine doppelten ZIP-Pfade; Austausch vor Öffnen erkannt/abgewiesen |
| Rename-Rotation | Datei öffnen, umbenennen, neue Datei gleichen Namens erzeugen | Alter und neuer Inhalt nicht verwechselt; eindeutiger Rotationsstatus; kein Verlust verschleiert |
| Copy-Truncate | Datei während Export kürzen und neu befüllen | Kürzung/Inkonsistenz markieren; keine Vollständigkeitsbehauptung; nicht wiederholt dieselben Bytes lesen |
| Aktiver Writer | Nach erfasster Länge fortlaufend anhängen | Export endet an Snapshot-Grenze, kein endloses Lesen; spätere Bytes als außerhalb markiert |
| Fehlerhafte Dateien | löschen, sperren, Rechte entziehen, Lesefehler, defektes UTF-8, extrem lange Zeile | Roh-ZIP erhält Bytes soweit lesbar; Manifest dokumentiert Fehler; Anonymisierung fällt nicht auf Rohdaten zurück |
| Zeitfilter | UTC-Grenzen, lokale Zeit/DST, unbekannte Zeitzone | `[von,bis)` eindeutig; MVP filtert Metadaten, späterer Eintragsfilter verwechselt dies nicht |
| Mehrzeilige Exception | `fixtures/server.fixture` | Alle Fortsetzungszeilen beim enthaltenen Record erhalten, eingebettete Zeitangabe startet keinen falschen Record, alle Level bleiben |
| Parallele Sessions | `fixtures/sessions.json`, FFmpeg-Dateien A/B | Überlappung und unbekannte Zuordnung transparent; keine automatische Entfernung „fremder“ Dateien |
| Bereits laufender/abgeschlossener Job | FFmpeg-Datei existiert vor Start, mtime vor Zeitfenster, Wiedergabe dauert an | Datei nicht wegen altem mtime ausgeschlossen; vollständige FFmpeg-Datei statt Zeilenfenster |
| ZIP/Abbruch | Lesefehler nach erstem Eintrag, Client-Abbruch, große generierte Dateien | Feste Puffer statt Archiv im RAM; Handles frei; Teilmanifest soweit abschließbar, sonst kein Erfolg; SHA256 passt |
| Clipboard/Browser | HTTPS, HTTP, Clipboard verweigert, fehlendes File-System-Access, über Limit | Manueller Copy-Fallback; begrenzter Blob-Fallback; keine still gekürzten Inhalte oder unbeschränkte Pufferung |
| Anonymisierung später | Identische synthetische technische Referenz über Dateien, Token über Puffergrenze | Gleicher Alias pro Export; kein Schlüssel/Token im Manifest; Parserfehler sichtbar; Originals unverändert |

Fixtures sind ausschließlich erfundene, kleine Beispiele. Rotation und aktive Schreibvorgänge müssen durch temporäre Dateien simuliert werden; ein statischer Text beweist diese Eigenschaften nicht. Vorher-/Nachher-Hashes der Originale prüfen. Kein produktives Log oder echter Identifikator ist erforderlich.
