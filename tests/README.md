# Vorbereitete gezielte Prüfungen

Dies ist eine Testplanung mit kleinen künstlichen Fixtures, **keine ausführbare Testsuite**. Kein zusätzlicher Test-Runner, keine CI und kein angeblich bestandener Lauf. Bei Implementierung mit dem gewählten .NET-Testwerkzeug und temporären Verzeichnissen umsetzen.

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
