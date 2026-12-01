# Architecture

One source tree targets net9/Jellyfin 10.11.11 and net10/Jellyfin 12.4.0. `IHasWebPages`/`PluginPageInfo` supplies a versioned embedded dashboard and native menu entry. Native package image metadata serves the icon; no core/web-file transformation is required.

- `LogManagerController` enforces native administrator authorization and authenticated owner isolation on catalog/export operations. A visible HTML page is not an authorization boundary.
- `LogFileCatalog` reads the native log directory, filters unsafe names/links and returns bounded metadata plus opaque, expiring references. Client-supplied paths are never accepted.
- `SafeLogFile` validates opened handles and filesystem identity. The Windows and Linux adapters reject unsafe replacements; unsupported platforms fail closed.
- `ExportService` opens validated handles, captures byte limits, streams bounded text/ZIP and writes completeness, per-file errors and SHA256 into the integrity manifest. Original files are read-only; active writes/rotation can prevent an atomic snapshot.
- The embedded UI uses separate single-flight refresh and export controllers, lifecycle cancellation, keyed rows and export-start selection/filter snapshots. Refresh never silently selects new/replaced IDs; missing references produce a visible warning. Status ownership keeps refresh results separate from export outcomes.

The plugin stores no log archive, diagnostic-session database or raw credentials and performs no external upload or anonymization. Security/browser/server limits are in the [user guide](user-guide.md). Future work belongs in the [roadmap](roadmap.md), not in the current API contract.
