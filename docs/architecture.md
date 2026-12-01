# Architektur – Jellyfin Log Manager

Aktueller veröffentlichter Stand: v0.1.1 für Jellyfin 10.11.11/net9 (0.1.1.0) und 12.4.0/net10 (0.1.1.1). Siehe [Dual-Platform-Nachweise](m2.0.md), [Review](m2-review.md) und [Entwicklungsleitfaden](development.md). Die folgende ursprüngliche M1-Architektur bleibt als Herkunft erhalten; Diagnostic Sessions und Anonymisierung bleiben Entwürfe.

Historischer M1-Stand vom 30.11.2026: M1 ist implementiert; [Umsetzungs- und Prüfnachweis](m1.md) beschreibt den tatsächlichen Stand. Die Abschnitte zu Diagnostic Sessions und Anonymisierung bleiben Entwürfe für M2/M3. Ziel: Server und Web 10.11.11, Assembly `Jellyfin.Plugin.LogManager`, Version `0.1.0.0`. Eigenständiges Plugin ohne ATC-Abhängigkeit. Quellen und geprüfte Revisionen: [Recherche](research.md).

## 1. Entscheidung zur Dashboard-Integration

Eine eigene, regulär eingebettete Plugin-Seite ist der bevorzugte Einstieg. `IHasWebPages`/`PluginPageInfo` bietet in 10.11.11 `EnableInMainMenu`, `DisplayName`, `MenuSection` und `MenuIcon`. Vorgesehen: „Jellyfin Log Manager“ unter Plugins, Icon `description`, englische und deutsche Texte, nur innerhalb eines eigenen Root-Containers gestaltete CSS-Regeln.

Die untersuchte native Log-Seite hat keinen ausgewiesenen Plugin-Hook für zusätzliche Auswahl- oder Toolbar-Aktionen. Eine Änderung der React-Seite durch DOM-/Bundle-Injektion wäre an interne Details gebunden. Helper und File Transformation zeigen zwar reversible Response-Transformation ohne notwendige Änderungen auf der Festplatte; daraus folgt keine versionsstabile Erweiterungsschnittstelle. Deshalb keine Core-Dateiänderung, keine verpflichtende Transformation und kein globaler DOM-Observer. Eine spätere optionale Integration benötigt einen eigenen, versionsgebundenen Nachweis.

Die Plugin-Seite selbst ist keine Sicherheitsgrenze: Der native HTML-Ressourcenendpunkt besitzt nicht denselben Zugriffsschutz wie die Log-Datenendpunkte. Jede Datenoperation muss unabhängig vom sichtbaren Menü native `RequiresElevation`-Autorisierung erzwingen. HTML/JS enthalten keine Protokolle oder Geheimnisse.

## 2. Kleinster sinnvoller Aufbau

| Baustein | Verantwortung |
|---|---|
| Eingebettete HTML/JS-Seite | Auswahl, Filter, Größen, lokalisierte Zustände, Kopieren/Download |
| LogFileCatalog | Native Log-Verzeichnis-Konfiguration, erlaubte Dateien, opaque Dateireferenzen, Metadaten |
| SnapshotReader | Sicheres Öffnen, begrenzte Momentaufnahme, Rotation/Fehler erkennen |
| ExportService | Rohdatei-ZIP und Text mit Dateitrennern, Manifest, Abbruch und Ressourcenlimits |
| Später: DiagnosticSessionService | Zeitfenster, Inventare, Kontext und transparente Zuordnung |
| Später: Anonymizer | Optionaler abgeleiteter Export, konsistente Referenzen |

Kein eigener Logging-Provider, kein neuer Log-Level, keine Änderung von `logging.default.json`, keine Playback-Filter. Kein Zugriff auf ATC-Konfigurationen. Vorgesehene Laufzeitabhängigkeiten: Jellyfin-Host-APIs, ASP.NET Core und .NET-Bibliotheken einschließlich `System.IO.Compression`; keine externen UI-Pakete oder ZIP-Bibliotheken. Host-DLLs werden nicht mitgeliefert. Konkrete NuGet-Versionen und transitive Lizenzen sind vor dem ersten Build erneut zu prüfen.

## 3. Native APIs und eigene Ergänzungen

`GET /System/Logs` liefert ein Array mit `Name`, `Size`, `DateCreated`, `DateModified`. Sortierung: Änderungszeit absteigend, Erstellungszeit absteigend, Name aufsteigend. `GET /System/Logs/Log?name=…` liefert eine einzelne Datei; beide sind administrativ geschützt. Die native Web-Seite benutzt diese APIs bereits.

Die Oberfläche kann diese APIs für die native Übersicht und einzelne Downloads verwenden. Sichere Mehrdatei-Snapshots benötigen zusätzlich einen eigenen Katalog mit derselben erlaubten Dateimenge. Dieser verwendet `IApplicationPaths.LogDirectoryPath` und die öffentlichen Dateisystem-Abstraktionen direkt, ohne HTTP-Aufrufe an den eigenen Server. Dateinamen sind keine zuverlässige Dateiversion und keine Playback-Zuordnung.

Eigene Routen unter `/LogManager`:

- `GET /Files`: Katalog mit temporären Dateireferenzen, Größe, Typ-Hinweis und Änderungszeit.
- `POST /Exports`: explizite Dateireferenzen, Exportmodus und Optionen; authentifizierte gestreamte Antwort, keine frei wählbaren Pfade.
- Später `POST /DiagnosticSessions`, `POST /DiagnosticSessions/{id}/Stop`, `GET /DiagnosticSessions/{id}`: ausschließlich eigene Sitzungsmetadaten.

Alle Routen prüfen den aktuellen nativen Administratorstatus. Opaque IDs ersetzen diese Prüfung nicht. Kein anonymer Export, keine gespeicherten Jellyfin-Tokens, keine Weitergabe von Tokens in Download-URLs. Plugin-Routen berücksichtigen den nativen Server-Basispfad und unterstützen Abbruchsignale.

## 4. Auswahl und Filter im MVP

- Jede Datei erhält eine Checkbox. „Alle auswählen“ betrifft ausdrücklich das gesamte gefilterte Ergebnis, nicht nur den sichtbaren Ausschnitt. „Auswahl aufheben“ entfernt die Auswahl vollständig. „Letzte 5/10/20“ verwendet die native Metadatensortierung innerhalb des Filters und ersetzt die Auswahl nach sichtbarer Erklärung.
- Auswahl wird nach Dateireferenz gehalten, niemals nach Listenindex. Ein Filterwechsel löscht sie nicht stillschweigend. Ausgewählte, ausgeblendete Dateien und ihre Gesamtgröße bleiben sichtbar; verschwundene/veränderte Dateien werden vor Export erneut geprüft.
- Dateinamensuche sowie Typfilter Server / FFmpeg Transcode / FFmpeg DirectStream / Sonstige / Unbekannt. Typen sind als Dateinamens-Heuristik gekennzeichnet; unbekannte Dateien bleiben erreichbar.
- Der Zeitraumfilter des MVP bezeichnet **Datei-Änderungszeiten**, keine zeilengenaue Sitzungsabgrenzung. UI und Manifest nennen diese Bedeutung. Interne Zeiten UTC, Darstellung lokal mit Zeitzone; Intervall `[von, bis)`.
- Dateigrößen in Bytes intern, menschenlesbare Einzel- und Gesamtgröße. Größe bei Auswahl ist eine Schätzung; beim Export tatsächlich gelesene Bytes werden separat erfasst.
- Kombiniertes Kopieren in deterministischer Reihenfolge, mit eindeutigen BEGIN-/END-Dateitrennern, Dateiname, laufender Nummer und Teilstatus. Nutzdaten werden als Text behandelt, niemals als HTML. Trennermetadaten müssen Zeilenumbrüche/Steuerzeichen entschärfen; die Originaldateien bleiben unverändert.
- English/Deutsch, verständliche Leer-, Lade-, Fehler- und Teilerfolgzustände, zugängliche Checkboxen und Tastaturbedienung. Keine Laufzeit-CDNs oder externen Fonts.

## 5. Speicherbegrenzung und Download

ZIP-Einträge werden nacheinander mit festen Puffern in einen `ZipArchive` im Create-Modus auf den Antwortstream geschrieben; ZIP64 bei Bedarf. Kein gesamtes Archiv in `MemoryStream`, kein `ReadAllBytes` für große Logs. Begrenzte Dateianzahl, parallele Exporte, Laufzeit und Gesamtbytes werden explizit konfiguriert und vor sowie während des Lesens geprüft. Abbruch schließt Handles und beendet ausschließlich den eigenen Export.

Browserseitig reicht ein gestreamter Server nicht aus: `response.blob()` hält sonst das ganze Archiv. Geplant ist ein authentifizierter Fetch-Stream in einen vom Benutzer gewählten File-System-Access-Schreibstream, wo der Browser dies unterstützt. Für andere Browser/HTTP-Installationen wird der Blob-Fallback auf zunächst 64 MiB begrenzt, einschließlich tatsächlicher Ausgabebytes; größere Auswahl muss aufgeteilt werden. Diese Grenze ist sichtbar, kein stilles Abschneiden. Die endgültige Browser-Matrix und Grenzen sind ein frühes MVP-Prüftor. Ein unbegrenzt großer Download in jedem HTTP-Browser ist damit ausdrücklich noch nicht zugesagt; alternative Download-Authentifizierung erst nach einem separaten Sicherheitsnachweis, keine selbst erfundene anonyme Ticket-API.

Clipboard benötigt zwangsläufig einen zusammenhängenden Text. Zunächst 8 MiB Grenze vor und während der Konvertierung; darüber ZIP anbieten. Auf HTTPS `navigator.clipboard`, bei fehlender Berechtigung oder HTTP ein auswählbares Textfeld und manuelles Kopieren, optional geprüftes `execCommand` als Komfort-Fallback. Keine unbeschränkte Browser-Pufferung und kein automatisches Kopieren beim Öffnen.

## 6. Dateisicherheit und Momentaufnahmen

Nur serverseitig inventarisierte `.log`-/`.txt`-Dateien im tatsächlichen Log-Verzeichnis. Keine vom Client kombinierbaren Dateipfade. Referenzen sind kurzlebig und an den anfragenden Administrator gebunden. Absolute Pfade, Laufwerks-/UNC-Angaben, Separatoren, NUL, Traversal und doppelt kodierte Varianten sind abzulehnen. Kanonischer Pfad und tatsächliches Ziel müssen innerhalb des erlaubten Verzeichnisses liegen; Reparse-/Symlink-Ausbrüche und Namenskollisionen werden abgelehnt. Revalidierung beim Öffnen und vor dem Lesen; plattformspezifischen Schutz gegen Austausch zwischen Prüfung und Öffnen gezielt testen.

Handles nach Möglichkeit mit `FileShare.ReadWrite | FileShare.Delete`. Beim Öffnen Länge und Dateidentität erfassen, höchstens bis zu dieser Länge lesen; nicht einem wachsenden EOF folgen. Append nach diesem Zeitpunkt ist außerhalb der Momentaufnahme. Kürzung, Ersatz, Löschung, Lesefehler oder unvollständiger letzter Eintrag werden als Teilstatus/Unbekannt erfasst. Kein atomarer Snapshot über alle Dateien wird versprochen. ZIP-Namen sind sichere, nummerierte Basenamen; keine absoluten Pfade oder doppelten Eintragsnamen.

Tritt ein Fehler nach Start der HTTP-Antwort auf, lässt sich der HTTP-Status nicht nachträglich korrigieren. Wenn möglich übrige Einträge und ein abschließendes Manifest mit Fehlern schreiben. Scheitert der ZIP-Abschluss, ist der Download ungültig; niemals Erfolg melden. Native Verzeichnisfehler dürfen im eigenen Katalog nicht als „keine Logs vorhanden“ verschleiert werden.

## 7. Diagnostic Sessions – spätere Ausbaustufe

Eine Sitzung definiert Start/Ende auf der Server-Uhr in UTC und getrennt konfigurierbaren Kontext davor/danach. Zustände: Recording → PostContext → Ready; Abbruch/Fehler separat. Ein Neustart markiert eine unterbrochene Erfassung, statt einen vollständigen Zeitraum vorzutäuschen. Gespeichert werden zunächst nur eigene Metadaten.

Am Start Dateiinventar mit Identitäten/Längen aufnehmen; am Ende und nach dem Nachlauf erneut erfassen. Dateiwächter sind Hinweise, nie alleinige Wahrheit. Rotation durch Rename/Recreate, Copy-Truncate, Schreibvorgänge und Prozessneustarts unterscheiden. Ein bereits gelöschtes oder vor der Erfassung wegrotiertes Byte kann nicht rückwirkend rekonstruiert werden. Unbekannte Abdeckung ausdrücklich ausweisen. Eine spätere optionale private, begrenzte Spool-Erfassung könnte dieses Risiko reduzieren; Originaldateien bleiben read-only.

**FFmpeg-Dateien immer vollständig als Momentaufnahme exportieren**, niemals nach Log-Level oder Einzelzeilen schneiden. Bereits vor Sitzungsstart laufende Jobs sind relevant. Auch ein FFmpeg-Prozess, der vor dem Start fertig war, kann noch abgespielte Transcoding-Daten erzeugt haben: Nur „seit Start geändert“ auszuwählen wäre falsch. Ohne belastbare Job-Zuordnung umfasst die konservative Auswahl alle bei Start vorhandenen FFmpeg-Logs sowie neue/geänderte Dateien bis zum Kontextende. Die möglicherweise große/mehrdeutige Auswahl wird angezeigt. Eine manuelle Einschränkung wird als solche im Manifest dokumentiert.

Native Session-/Transcoding-Metadaten dürfen bei der Zuordnung helfen. `ITranscodeManager.GetTranscodingJob(playSessionId)` und `TranscodingJob` liefern Laufzeitkontext, aber im untersuchten Vertrag keinen verlässlichen direkten FFmpeg-Logdateipfad. `Path` bezeichnet den Transcoding-Pfad und darf nicht ungeprüft als Logpfad behandelt werden. Dateiname, Änderungszeit, Geräte-/Benutzername sind kein eindeutiger Beweis einer Sitzung. Parallele Wiedergaben daher mit Zuordnung sicher / möglich / unbekannt und allen mehrdeutigen Dateien ausweisen. Keine Jobs beenden, keine neue Playback-Interception nur für Logexport.

Für Serverlogs ist später ein **struktureller Zeitfensterexport** möglich: Zeitstempel starten logische Einträge, Fortsetzungszeilen einschließlich kompletter Exceptions gehören dazu. Alle Log-Level und die Reihenfolge erhalten, keine semantische Bewertung „irrelevanter“ Zeilen. Unbekannte Formate, unklare Zeitzonen oder verwaiste Fortsetzungen führen zum vollständigen Rohdatei-Fallback mit Hinweis; nicht zu stillem Verlust. Ein am Erfassungsende noch wachsender Eintrag bleibt als unvollständig markiert. Vollständiger Rohdateiexport bleibt unabhängig von jedem Zeitfilter möglich.

## 8. Exportmanifest und Vollständigkeit

Beispiel: [export-manifest.example.json](export-manifest.example.json). Das Manifest steht am Ende des Archivs und enthält mindestens:

- Formatversion, Plugin-/Zielversion, Exportzeit, Modus und Exportreferenz.
- Gewünschtes und effektives UTC-Zeitfenster, Zeitzone, Vor-/Nachlauf sowie angewandte Filter und ihre Semantik.
- Quelldatei/Alias, Archivname, erwartete und gelesene Bytes, SHA256 der exportierten Bytes, Änderungs-/Snapshot-Zeiten, aktiv/rotiert/gekürzt, Zuordnungssicherheit und bereinigte Fehler.
- Anonymisierungsmodus und Grenzen; niemals geheime Schlüssel oder die Alias-Rückzuordnung exportieren.
- Getrennte Aussagen zu Dateibytes, vollständigen logischen Einträgen und Abdeckung des gesamten Testzeitraums: `complete`, `partial` oder `unknown`. Erfolgreiches ZIP-Schreiben beweist keine vollständige Sitzungserfassung.

## 9. Optionale Anonymisierung

Erst nach verlässlichem Rohdatenexport. Sie erzeugt eine abgeleitete Kopie; Rohdatenexport bleibt eine explizite Alternative. Kein externer Dienst. Pro Export zufälliger Schlüssel mit konsistenten HMAC-Aliasen über alle Dateien, Trennermetadaten und Manifest. Derselbe technische Identifikator bleibt korrelierbar; Schlüssel und Rohwert-Zuordnung werden nicht ausgegeben oder dauerhaft gespeichert. Opaque IDs nicht pauschal normalisieren; nur eindeutig bekannte Darstellungen, etwa GUIDs, vereinheitlichen.

Bekannte Authentifizierungsfelder werden vollständig maskiert. URLs, Pfade, Nutzer-/Gerätenamen und IP-Adressen benötigen eigene, getestete Regeln. Freitext kann unbekannte Geheimnisse enthalten; keine Garantie vollständiger Anonymität. Bestehende pseudonymisierte Kennungen erlauben nicht automatisch eine Rekonstruktion fremder Zusammenhänge.

Streaming-Decoder muss über Puffergrenzen hinweg korrekt arbeiten. Außergewöhnlich große Einträge brauchen eine begrenzte private Zwischenablage auf Disk oder einen klaren Fehler. Parser-/Encodingfehler dürfen im Anonymisierungsmodus niemals still auf Rohdaten zurückfallen: Export abbrechen oder Teilfehler ausweisen; Rohdaten nur durch eine neue ausdrückliche Auswahl. Zeilen und Level bleiben erhalten, keine inhaltliche Relevanzfilterung.

## 10. Nachweise und Grenzen

M1-Nachweise unter Windows: authentifizierter ZIP-Transport, echter HTTP-Clipboard-/Download-Fallback, Grenzen/Abbruch, native Menü-/Lifecycle-Integration, Dateiaustausch/Rotation und gestreamter 128-MiB-Export. Der Linux-Handle-Adapter ist gezielt unter musl mit statx, Identitätswechsel, Symlink-Abweisung, Rotation, Append und Truncate geprüft; ein vollständiger Linux-Jellyfin-Laufzeitnachweis steht aus. Details: [m1.md](m1.md). Diagnostic-Session-Abdeckung und Anonymisierung bleiben spätere Prüftore. Zusätzlich ist 12.4.0 nativ unter Windows geprüft (siehe m2.0.md); andere Jellyfin-Versionen sind nicht zugesagt.
