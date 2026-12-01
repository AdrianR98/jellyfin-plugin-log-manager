# Jellyfin Log Manager

Select, filter, copy and export complete Jellyfin server and FFmpeg log files from a native administrator dashboard. **Version 0.1.0.0 targets Jellyfin Server and Web 10.11.11.** This plugin is independent of Audio Transcoding Control.

**Unpublished 0.1.1 candidate:** shared code for Jellyfin 10.11.11/net9 (0.1.1.0) and 12.4.0/net10 (0.1.1.1), automatic metadata refresh, Today/Yesterday, per-file actions, sticky export controls and native plugin icon. See [M2 verification, screenshots and package hashes](docs/m2.0.md). The public catalog still serves v0.1.0; no candidate URLs are activated.

## Install

1. Open Jellyfin **Dashboard → Plugins → Repositories → Add**.
2. Add `https://raw.githubusercontent.com/AdrianR98/jellyfin-plugin-log-manager/main/manifest.json`.
3. Find **Jellyfin Log Manager** in the catalog and install **0.1.0.0**.
4. Restart Jellyfin yourself. Open **Dashboard → Plugins → Jellyfin Log Manager** in the sidebar.

[Release and ZIP](https://github.com/AdrianR98/jellyfin-plugin-log-manager/releases/tag/v0.1.0) · [Catalog manifest](https://raw.githubusercontent.com/AdrianR98/jellyfin-plugin-log-manager/main/manifest.json)

## Features

On the 0.1.1 development branch, the list loads on entry/reentry and refreshes every five seconds after completion while the page is active/visible, without overlapping requests. It retains filters, remaining selections and keyed rows; newly added files stay unselected and removed files are deselected. Live status reports refresh failures and last successful update. Inventory and filtered/selected totals remain distinct. Exports keep the selection/filter snapshot captured before asynchronous work.

Today/Yesterday use local calendar boundaries, including DST. Per-file Copy and Download leave bulk selection unchanged; Download creates a one-file ZIP with the integrity manifest through the existing safe endpoint. Limit warnings are situational; all existing server/browser limits still apply. Raw exports can contain secrets and must be reviewed before sharing.

- Checkboxes, select all filtered files, clear selection, latest 5/10/20.
- Filename search, filename-based log type hints and local date/time filters using **file modification time**, not individual log-line timestamps.
- File sizes and selected total. Filtering preserves selections and reports hidden selections. Latest 5/10/20 replaces the current selection using modified time, created time and filename.
- Combined copy with unique file boundaries and per-file status. On unencrypted HTTP, a selectable text area and **Ctrl+C** provide the clipboard fallback.
- ZIP export streams complete file snapshots and includes `export-manifest.json` with SHA256, bytes read, observed changes, rotation/truncation and errors. Check the manifest before assuming complete coverage.
- English by default, optional German; native light/dark themes, keyboard focus and narrow layouts. [Screenshots](docs/m1.md#screenshots).

Originals are never modified or deleted. Only authenticated administrators can access data and exports. No raw credentials are stored by the plugin, no tokens appear in download URLs, and nothing is automatically sent to an external service. **Raw exported logs can contain secrets; review them before sharing. There is no anonymization in M1.**

## Limits and behavior

Copy responses are limited to **8 MiB including boundaries/manifest**. The HTTP/unsupported-browser ZIP fallback is limited to **64 MiB of archive data**, with an additional conservative preflight estimate. Larger selections are disabled; export fewer files. A single file exceeding this fallback cannot be ZIP-downloaded by this page on insecure HTTP. Native Jellyfin's single-file log download remains available separately.

Where available on a secure origin, the native browser file picker writes ZIP data directly to disk and avoids the Blob limit. Browser support and permissions vary. Picker denial/cancellation does not fall back to an unbounded buffer.

Server defaults: 128 selected files, 512 MiB of source bytes, two concurrent exports and 120 seconds per streaming response. Administrators may change `MaxFilesPerExport`, `MaxExportMiB`, `MaxConcurrentExports`, `ExportTimeoutSeconds` through the regular plugin configuration API or its own XML configuration while stopped. Hard bounds: 256 files / 4096 MiB / four exports / 600 seconds. Catalog: at most 2000 files, 16 simultaneous administrator catalogs, references valid for 10 minutes. Reload expired references and review selections; stale selections are not silently reassigned.

Files are read to the length captured at opening, with fixed buffers. Active appenders, rotation and copy-truncate prevent an atomic snapshot guarantee; changes detectable through handles are recorded. In-place writes or truncate-and-regrow races cannot always be reconstructed. A successful ZIP transfer does not prove a complete diagnostic session. File-name collisions, unsafe names and links are rejected with an unavailable-file count. Errors do not silently become an empty directory.

**Verified runtime:** Windows, Jellyfin Server/Web 10.11.11 and Microsoft Edge over actual insecure HTTP, including clipboard and download fallback. The Linux handle adapter passed focused musl tests for statx identity, symlink rejection, rotation, append and truncate; it requires procfs/statx. A full Linux Jellyfin runtime was not tested. Other operating systems fail closed. No compatibility claim for newer Jellyfin versions.

## Uninstall

Uninstall **Jellyfin Log Manager** through Dashboard → Plugins and restart Jellyfin. Only this plugin's package/configuration belongs to it; it never changes the web installation or original logs. No Diagnostic Session database or export spool is created. Downloaded copies belong to the administrator and remain where saved.

## Development

.NET SDK 9 is required. `dotnet test -c Release` builds and runs the focused automated cases. `python scripts/package.py` creates the allowlisted release ZIP and checksums under ignored `work/` and updates the catalog manifest. No host DLLs, PDBs, credentials, raw lab logs or development dependencies enter the package.

- [M1 implementation and runtime evidence](docs/m1.md)
- [Architecture](docs/architecture.md), [source/license research](docs/research.md), [roadmap](docs/roadmap.md)
- [Tests and isolated lab reproduction](tests/README.md)

One version sequence, one permanent GUID and one manifest. No separate Stable/Preview/RC channels or CI workflows.

## License

Original project code and documents: **GPL-3.0-only**, [LICENSE](LICENSE). No third-party plugin/web implementation was copied. Host/build dependency notices: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
