# Entwicklungsroadmap

Stand: 30.11.2026. M1 als reguläre Version 0.1.0.0 veröffentlicht; native öffentliche Kataloginstallation und aktives Plugin nach Neustart nachgewiesen. Reihenfolge bewusst einfach; keine separaten Release-Kanäle und keine CI-Einführung. [Nachweise](m1.md).

## M0 – Projekt und Architektur (abgeschlossen)

Abgeschlossen: unabhängige Projektmetadaten, gepinnte Quellcode-/Lizenzrecherche, Entscheidung für eigene native Dashboard-Seite, Export-/Sicherheitsarchitektur, Diagnostic-Session-Konzept und vorbereitete synthetische Testfälle.

Ergebnis sind Dokumente und Fixtures. Keine Produktionslogs importiert, keine Runtime-Funktionen oder Testsuite vorgetäuscht. Native Log-UI-Injektion ist keine Voraussetzung.

## M1 – MVP, Version 0.1.0.0 (implementiert)

Eigene GUID: `6577b3b3-0a8d-42c0-88c5-e38ae3b23974`. 26 automatisierte Fälle bestanden; native Windows-Laufzeitprüfung mit EN/DE, echtem HTTP-Clipboard-/ZIP-Fallback, hell/dunkel, 390-px-Layout, Fehlerbehandlung und Abbruch erfolgreich. Linux-Dateiadapter gezielt geprüft. Das bestehende Formatbeispiel für Diagnostic Sessions ist weiterhin ein Zukunftsentwurf; echte M1-Exporte enthalten nur Rohdatei-Momentaufnahmen. Öffentliche Kataloginstallation einschließlich Neustart, aktivem Plugin und identischer Release-DLL erfolgreich.

1. Kleine Plugin-Struktur mit eigener dauerhafter GUID, `Jellyfin.Plugin.LogManager`, net9.0, Jellyfin 10.11.11. Native Menüseite, eingebettete Ressourcen, EN/DE.
2. Früh die schwierigen Grenzen prüfen: native Admin-Autorisierung, sicherer Dateikatalog, authentifizierter Streaming-Download/Browser-Fallback und feste Speicherlimits. Bei fehlendem Schutz keinen öffentlichen Export freigeben.
3. Checkbox-Auswahl, Alle/Keine/Letzte 5/10/20, Name/Typ/Dateiänderungszeit, Einzel- und Gesamtgröße. Unsichtbare Auswahlen transparent halten.
4. Kombiniertes Kopieren mit Dateitrennern und HTTP-Fallback; Rohdatei-ZIP mit Manifest, begrenztem Browser-Fallback, SHA256 und nachvollziehbaren Teilfehlern. Kein Log-Inhalt wird automatisch gekürzt.
5. Wenige gezielte automatisierte Tests anhand [tests/README.md](../tests/README.md), Release-Build und native Dashboard-Prüfung in einer isolierten 10.11.11-Instanz. Keine produktive Installation.

Abnahme: Nicht-Admins zuverlässig abgewiesen; Traversal/Rotation abgesichert; Kopieren/ZIP funktioniert mit definierten Grenzen; Originaldateien bytegleich; UI zeigt Teilfehler und Größenlimits. Erst dann erstes Installationspaket/Manifest/Release. Eine Versionsfolge `0.1.0.0`, Tag `v0.1.0`, keine Stable-/Preview-/RC-Aufteilung.

## M2 – Dual-Platform und UI (v0.1.1 veröffentlicht)

Gemeinsame Builds für Jellyfin 10.11.11 und 12.4.0, automatische Metadatenaktualisierung und Auswahlpflege, Schnellauswahl, Einzeldateiaktionen, kompakte Oberfläche und natives Plugin-Bild. 28 Tests je Zielplattform und gezielte native/UI-Prüfung abgeschlossen. [M2-Nachweise](m2.0.md). Kumulativer Review und nutzerbestätigte produktive Abnahme vom 01.12.2026 abgeschlossen; regulär als v0.1.1 mit beiden Zielpaketen veröffentlicht. [Release](releases/v0.1.1.md).

## Später – Diagnostic Sessions

Zuerst Zeitfenster und Vor-/Nachlauf, Inventare, Neustart-/Rotationszustände sowie vollständige FFmpeg-Momentaufnahmen implementieren. Dann optional struktureller Zeitfensterexport von Serverlogs mit mehrzeiligen Einträgen. Vollständiger Rohdatenexport bleibt erhalten.

Abnahme: Die vorbereiteten Rotations-, Parallelitäts-, Zeit- und Exception-Fälle sind nachvollziehbar; fehlende oder mehrdeutige Abdeckung wird ehrlich ausgewiesen. Keine garantierte Session-Zuordnung aus Dateinamen. Eigene Session-Metadaten und optionale temporäre Dateien erhalten begrenzte Aufbewahrung; fremde Logs werden nie bereinigt.

## Danach – Optionale Anonymisierung

Ein gemeinsamer Alias-Kontext pro Export, strukturierte Maskierung von Geheimnissen, überprüfte Puffergrenzen, Dateinamen/Manifest einbeziehen. Fehler führen nicht zu heimlichem Rohdatenexport. Grenzen der Freitext-Erkennung sichtbar erläutern.

Abnahme: Gleiche technische Kennung in mehreren Dateien bleibt gleich zugeordnet; keine Roh-Geheimnisse in vorgesehenen strukturierten Feldern; Rohdatenexport weiterhin ausdrücklich wählbar. Kein externer Dienst.

## Später nur bei Bedarf

Weitere Jellyfin-Versionen nach eigener Kompatibilitätsprüfung. Eine optionale Erweiterung direkt in der nativen Protokollübersicht nur bei belastbarem Erweiterungsvertrag oder klar versionierter, reversibler Lösung. Kein Tailing, keine Log-Level-Verwaltung, kein Playback-Manager und keine automatische externe Übertragung als versteckte MVP-Erweiterung.
