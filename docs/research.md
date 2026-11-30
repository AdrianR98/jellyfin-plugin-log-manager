# Recherche und Lizenzprüfung

Stand: 30.11.2026. Quellcodeprüfung, kein Laufzeittest dieser Drittanbieter-Plugins. Verlinkte Revisionen machen die Grundlage reproduzierbar. Keine Implementierung wurde übernommen; insbesondere ist ein aktueller Upstream-Branch kein Nachweis für Kompatibilität mit 10.11.11.

## Untersuchte Projekte

| Projekt / geprüfte Revision | Befund und Konsequenz |
|---|---|
| [Jellyfin Helper](https://github.com/JellyPlugins/jellyfin-helper/tree/952f1ceef89fca6bba6c755beb4675c7091f1c46) | Eigene administrative Log-API und begrenzter In-Memory-Ringpuffer für Plugin-Meldungen; kein vollständiges Archiv aller Jellyfin-Logdateien. Der Discovery-Teil injiziert bei Auslieferung ein Script in die Web-Shell. Das vermeidet Disk-Patches, greift aber in Response/Cache/Kompression ein. Für Log Manager weder Ringpuffer als Rohdatenersatz noch Shell-Injektion übernehmen. |
| [ObnoxiousLogs](https://github.com/obnoxiousmods/obnoxiousLogs/tree/dbcbcef518412210a46115f1547750f24c46a309) | Fokus Watch-History-Dashboard und zusätzliche Playback-Start-/Stop-Meldungen, nicht unveränderter Mehrdatei-Export. Eigene Plugin-Seiten sind ein Integrationsbeispiel; keine zusätzliche Playback-History-Datenbank für Log Manager nötig. README-Versionsangaben allein belegen keine Zielkompatibilität. |
| [Jellyfin Log Settings](https://github.com/lyarenei/jellyfin-plugin-logsettings/tree/c4c2aebd1fae629373b6af785db10f9b8a92466c) | Administrative API liest/schreibt `logging.default.json`; eingebettete Konfigurationsseite. Untersuchtes Projekt zielt auf net8.0/Jellyfin 10.10.0. Andere Aufgabe und kein Kompatibilitätsbeweis für 10.11.11. Log Manager ändert diese Datei nicht. |
| [File Transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation/tree/2dd4279bc7aedd082de0639278f9142ead229a52) | Middleware transformiert registrierte Web-Responses, behandelt Kompression und unterstützt virtuelle Ressourcen/Callbacks. Reversibler als permanente Core-Dateiänderungen, jedoch zusätzliche Eingriffsschicht mit Versions- und Integrationsrisiken. Keine notwendige Abhängigkeit für eine eigene Plugin-Seite. |

Direkt geprüfte Kerndateien:

- Helper: [LogsController](https://github.com/JellyPlugins/jellyfin-helper/blob/952f1ceef89fca6bba6c755beb4675c7091f1c46/Jellyfin.Plugin.JellyfinHelper/Api/LogsController.cs), [PluginLogService](https://github.com/JellyPlugins/jellyfin-helper/blob/952f1ceef89fca6bba6c755beb4675c7091f1c46/Jellyfin.Plugin.JellyfinHelper/Services/PluginLog/PluginLogService.cs), [ScriptInjectionStartupFilter](https://github.com/JellyPlugins/jellyfin-helper/blob/952f1ceef89fca6bba6c755beb4675c7091f1c46/Jellyfin.Plugin.JellyfinHelper/Services/WebInjection/ScriptInjectionStartupFilter.cs).
- Log Settings: [LogSettingsController](https://github.com/lyarenei/jellyfin-plugin-logsettings/blob/c4c2aebd1fae629373b6af785db10f9b8a92466c/Jellyfin.Plugin.LogSettings/Api/LogSettingsController.cs).
- File Transformation: [Middleware](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation/blob/2dd4279bc7aedd082de0639278f9142ead229a52/src/Jellyfin.Plugin.FileTransformation/Infrastructure/FileTransformationMiddleware.cs), [Callback-Behandlung](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation/blob/2dd4279bc7aedd082de0639278f9142ead229a52/src/Jellyfin.Plugin.FileTransformation/Helpers/TransformationHelper.cs).

## Native Implementierung 10.11.11

Server-Revision: `1fbd8739292cce610231be93daf43368733edf63`.

- [SystemController](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/Jellyfin.Api/Controllers/SystemController.cs): `/System/Logs` und `/System/Logs/Log`, administrative Autorisierung, Dateiauswahl im konfigurierten Log-Verzeichnis. Einzelabruf mit lesbarem Stream, aber keine gemeinsame atomare Momentaufnahme und keine Batch-/Session-Export-API.
- [LogFile-Modell](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/MediaBrowser.Model/System/LogFile.cs): Dateiname, Größe, Erstellungs- und Änderungszeit. Keine verlässliche Session-/Job-Zuordnung.
- [PluginPageInfo](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/MediaBrowser.Model/Plugins/PluginPageInfo.cs) und [DashboardController](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/Jellyfin.Api/Controllers/DashboardController.cs): native eigene Plugin-Seite/Menüintegration möglich. Datensicherheit muss im eigenen Controller durchgesetzt werden, nicht durch Verstecken des Menüs.
- [ITranscodeManager](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/MediaBrowser.Controller/MediaEncoding/ITranscodeManager.cs) und [TranscodingJob](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/MediaBrowser.Controller/MediaEncoding/TranscodingJob.cs): Playback-Kontext verfügbar, aber kein öffentliches garantiertes Logdatei-Zuordnungsfeld im untersuchten Job-Vertrag. Keine Namensheuristik als Gewissheit verkaufen.

Web 10.11.11, Revision `35c0793ece3adbd247eab290ae1effab851f3d37`:

- [LogItemList](https://github.com/jellyfin/jellyfin-web/blob/35c0793ece3adbd247eab290ae1effab851f3d37/src/apps/dashboard/features/logs/components/LogItemList.tsx) zeigt Dateiname und Änderungszeit; die Einzelansicht bietet Kopieren/Download. Kein ausgewiesener Plugin-Erweiterungspunkt für Batch-Aktionen in den untersuchten Komponenten.
- [useServerLog](https://github.com/jellyfin/jellyfin-web/blob/35c0793ece3adbd247eab290ae1effab851f3d37/src/apps/dashboard/features/logs/api/useServerLog.ts) verwendet die native System-API. [Einzelansicht](https://github.com/jellyfin/jellyfin-web/blob/35c0793ece3adbd247eab290ae1effab851f3d37/src/apps/dashboard/routes/logs/file.tsx) hält Logtext im Browser und erzeugt einen Blob für Download: kein Muster für unbegrenzt große Mehrdatei-Exporte.

## Neuere native Protokollansicht

Vergleich mit veröffentlichtem Web **12.4**, Revision `0a580ce8df89282dfd120b6d5efb8e106da23bd5` (keine angenommene Plugin-Unterstützung für 12.x):

- [Einzelansicht](https://github.com/jellyfin/jellyfin-web/blob/0a580ce8df89282dfd120b6d5efb8e106da23bd5/src/apps/dashboard/routes/logs/file.tsx) ergänzt einen Watch-Modus mit 2-Sekunden-Aktualisierung und Scroll-Verhalten.
- [LogButtonGroup](https://github.com/jellyfin/jellyfin-web/blob/0a580ce8df89282dfd120b6d5efb8e106da23bd5/src/apps/dashboard/features/logs/components/LogButtonGroup.tsx) enthält Copy, Download und Watch/Unwatch.
- [LogItemList](https://github.com/jellyfin/jellyfin-web/blob/0a580ce8df89282dfd120b6d5efb8e106da23bd5/src/apps/dashboard/features/logs/components/LogItemList.tsx) verbessert den Umbruch langer Namen. Auch dort in den untersuchten Komponenten keine Checkbox-Batchauswahl oder ZIP-Sessions.

Konsequenz: native Entwicklungen berücksichtigen, aber die Zielinstallation 10.11.11 nicht durch einen Core-Backport erweitern. Watch/Tailing gehört nicht zum angeforderten Mindestumfang.

## Lizenzentscheidung

Die LICENSE-Dateien der vier Drittanbieter-Plugins enthalten GNU GPL Version 3; die native Server-/Web-Quelle GNU GPL Version 2. Das ist eine Prüfung der vorhandenen Lizenztexte, keine pauschale Aussage „or later“ für jede einzelne Quelldatei. Einzelne Header, Ausnahmen und transitive Abhängigkeiten müssen bei einer tatsächlichen Übernahme separat geprüft werden.

**Es wurde kein fremder Implementierungscode übernommen.** Geplant ist eine eigene Implementierung unter GPL-3.0-only mit öffentlichen Host-Schnittstellen. Keine Codekopie aus dem GPLv2-Web-Frontend, keine externen Plugin-DLLs im Paket. Pin-genaue Lizenzlinks stehen in [THIRD-PARTY-NOTICES](../THIRD-PARTY-NOTICES.md). Bei späterem Reuse: Dateiherkunft und Rechte prüfen, kompatible Lizenz/Attribution erhalten, Source-Angebot und Notices vor Veröffentlichung prüfen. Unklare Lizenz ist ein Übernahmeblocker.
