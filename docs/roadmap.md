# Entwicklungsroadmap

Stand: 30.11.2026. Reihenfolge bewusst einfach; keine separaten Release-Kanäle und keine CI-Einführung. Noch kein installierbares Plugin.

## M0 – Projekt und Architektur (dieser Stand)

Abgeschlossen: unabhängige Projektmetadaten, gepinnte Quellcode-/Lizenzrecherche, Entscheidung für eigene native Dashboard-Seite, Export-/Sicherheitsarchitektur, Diagnostic-Session-Konzept und vorbereitete synthetische Testfälle.

Ergebnis sind Dokumente und Fixtures. Keine Produktionslogs importiert, keine Runtime-Funktionen oder Testsuite vorgetäuscht. Native Log-UI-Injektion ist keine Voraussetzung.

## M1 – MVP, Zielversion 0.1.0.0

1. Kleine Plugin-Struktur mit eigener einmaliger GUID, `Jellyfin.Plugin.LogManager`, net9.0, Jellyfin 10.11.11. Native Menüseite, eingebettete Ressourcen, EN/DE. GUID erst bei Implementierungsbeginn festlegen und anschließend erhalten.
2. Früh die schwierigen Grenzen prüfen: native Admin-Autorisierung, sicherer Dateikatalog, authentifizierter Streaming-Download/Browser-Fallback und feste Speicherlimits. Bei fehlendem Schutz keinen öffentlichen Export freigeben.
3. Checkbox-Auswahl, Alle/Keine/Letzte 5/10/20, Name/Typ/Dateiänderungszeit, Einzel- und Gesamtgröße. Unsichtbare Auswahlen transparent halten.
4. Kombiniertes Kopieren mit Dateitrennern und HTTP-Fallback; Rohdatei-ZIP mit Manifest, begrenztem Browser-Fallback, SHA256 und nachvollziehbaren Teilfehlern. Kein Log-Inhalt wird automatisch gekürzt.
5. Wenige gezielte automatisierte Tests anhand [tests/README.md](../tests/README.md), Release-Build und native Dashboard-Prüfung in einer isolierten 10.11.11-Instanz. Keine produktive Installation.

Abnahme: Nicht-Admins zuverlässig abgewiesen; Traversal/Rotation abgesichert; Kopieren/ZIP funktioniert mit definierten Grenzen; Originaldateien bytegleich; UI zeigt Teilfehler und Größenlimits. Erst dann erstes Installationspaket/Manifest/Release. Eine Versionsfolge `0.1.0.0`, Tag `v0.1.0`, keine Stable-/Preview-/RC-Aufteilung.

## M2 – Diagnostic Sessions

Zuerst Zeitfenster und Vor-/Nachlauf, Inventare, Neustart-/Rotationszustände sowie vollständige FFmpeg-Momentaufnahmen implementieren. Dann optional struktureller Zeitfensterexport von Serverlogs mit mehrzeiligen Einträgen. Vollständiger Rohdatenexport bleibt erhalten.

Abnahme: Die vorbereiteten Rotations-, Parallelitäts-, Zeit- und Exception-Fälle sind nachvollziehbar; fehlende oder mehrdeutige Abdeckung wird ehrlich ausgewiesen. Keine garantierte Session-Zuordnung aus Dateinamen. Eigene Session-Metadaten und optionale temporäre Dateien erhalten begrenzte Aufbewahrung; fremde Logs werden nie bereinigt.

## M3 – Optionale Anonymisierung

Ein gemeinsamer Alias-Kontext pro Export, strukturierte Maskierung von Geheimnissen, überprüfte Puffergrenzen, Dateinamen/Manifest einbeziehen. Fehler führen nicht zu heimlichem Rohdatenexport. Grenzen der Freitext-Erkennung sichtbar erläutern.

Abnahme: Gleiche technische Kennung in mehreren Dateien bleibt gleich zugeordnet; keine Roh-Geheimnisse in vorgesehenen strukturierten Feldern; Rohdatenexport weiterhin ausdrücklich wählbar. Kein externer Dienst.

## Später nur bei Bedarf

Weitere Jellyfin-Versionen nach eigener Kompatibilitätsprüfung. Eine optionale Erweiterung direkt in der nativen Protokollübersicht nur bei belastbarem Erweiterungsvertrag oder klar versionierter, reversibler Lösung. Kein Tailing, keine Log-Level-Verwaltung, kein Playback-Manager und keine automatische externe Übertragung als versteckte MVP-Erweiterung.
