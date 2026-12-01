# Log access, exports and limits

For v0.1.1 on Jellyfin 10.11.11 and 12.4.0. [Documentation index](README.md).

## Selection and refresh

The list refreshes on entry and every five seconds after completion while visible. Hidden tabs pause refresh. Filters and remaining selections are retained. New files are unselected; no-longer-offered references are removed with a warning, including when a catalog is incomplete. Wait for refresh, review selection and retry. A started export keeps its original snapshot.

Latest and Today/Yesterday replace the selection within current filters; dates use local calendar boundaries and file modification time, not individual log lines. Individual Copy/Download ZIP leaves multiselection unchanged. ZIP includes an integrity manifest even for one file.

## Limits and behavior

Copy responses are limited to **8 MiB including boundaries/manifest**. The HTTP/unsupported-browser ZIP fallback is limited to **64 MiB of archive data**, with an additional conservative preflight estimate. Larger selections are disabled; export fewer files. A single file exceeding this fallback cannot be ZIP-downloaded by this page on insecure HTTP. Native Jellyfin's single-file log download remains available separately.

Where available on a secure origin, the native browser file picker writes ZIP data directly to disk and avoids the Blob limit. Browser support and permissions vary. Picker denial/cancellation does not fall back to an unbounded buffer.

Server defaults: 128 selected files, 512 MiB of source bytes, two concurrent exports and 120 seconds per streaming response. Administrators may change `MaxFilesPerExport`, `MaxExportMiB`, `MaxConcurrentExports`, `ExportTimeoutSeconds` through the regular plugin configuration API or its own XML configuration while stopped. Hard bounds: 256 files / 4096 MiB / four exports / 600 seconds. Catalog: at most 2000 files, 16 simultaneous administrator catalogs, references valid for 10 minutes. Wait for automatic refresh, review the changed selection and retry; stale references are never reassigned by filename.

Files are read to the length captured at opening, with fixed buffers. Active appenders, rotation and copy-truncate prevent an atomic snapshot guarantee; changes detectable through handles are recorded. In-place writes or truncate-and-regrow races cannot always be reconstructed. A successful ZIP transfer does not prove a complete diagnostic session. File-name collisions, unsafe names and links are rejected with an unavailable-file count. Errors do not silently become an empty directory.

**Verified runtime:** Windows, Jellyfin Server/Web 10.11.11 and 12.4.0, including native loading/API/catalog checks. M1 established actual insecure-HTTP clipboard/download fallback in Edge; the dual-platform release adds focused UI/lifecycle/export checks. The Linux handle adapter passed focused musl tests for statx identity, symlink rejection, rotation, append and truncate; it requires procfs/statx. A full Linux Jellyfin runtime was not tested. Other operating systems fail closed. Other Jellyfin versions are not certified.

## Uninstall

Uninstall **Jellyfin Log Manager** through Dashboard → Plugins and restart Jellyfin. Only this plugin's package/configuration belongs to it; it never changes the web installation or original logs. No Diagnostic Session database or export spool is created. Downloaded copies belong to the administrator and remain where saved.

