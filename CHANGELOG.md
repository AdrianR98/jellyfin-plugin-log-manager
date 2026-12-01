# Changelog

## Maintenance

- Consolidate current documentation, remove obsolete reports/screenshots and retired development helpers, and retain timestamp reproduction tools where relevant. No runtime, package, manifest or version change.

## 0.1.1 — 2026-12-01

- Share source/tests between 10.11.11/net9 (0.1.1.0) and 12.4.0/net10 (0.1.1.1); keep GUID/catalog and native admin/file/export safety.
- Use regular native token headers, versioned dashboard routes and target-specific export manifest versions.
- Add single-flight metadata auto-refresh, visibility/lifecycle cleanup, stale-response rejection, retained keyed selections and live/inventory status.
- Add local-calendar Today/Yesterday, per-file copy/one-file ZIP, scoped menus and sticky export toolbar; remove permanent explanatory UI clutter.
- Native plugin icon and paired public release packages in one catalog. 28 tests passed per target, focused native API and UI checks; approved packages published without rebuilding.

- Review corrections harden export cleanup and package identity checks, retain export status across refresh/language changes, show removed-reference warnings and explicitly label single-file ZIP actions.
- User confirmed live refresh, selection retention and ZIP export on the Jellyfin-12 production setup; combined text export was also used. See docs/compatibility.md.

## 0.1.0.0 — 2026-11-30

- First installable release for Jellyfin Server/Web 10.11.11; independent GUID `6577b3b3-0a8d-42c0-88c5-e38ae3b23974`.
- Native dashboard sidebar entry, English/German UI, responsive scoped styles and theme compatibility.
- Checkbox selection, select all/none/latest 5/10/20; filename, type and file-modification-time filtering; individual and selected sizes. Hidden selections are retained and counted.
- Combined copy with unique per-export file boundaries and manual HTTP clipboard fallback.
- Streaming ZIP of complete raw file snapshots with SHA256 and per-file completeness/errors in `export-manifest.json`.
- Native admin policy on every endpoint, user-bound expiring references, post-open file identity/path validation, rotation/truncation detection, bounded buffers, cancellation, concurrency/time/size limits.
- Copy response limit 8 MiB; browser Blob fallback limit 64 MiB. Secure supported browsers can use a file picker for larger ZIPs up to configured server limits.
- Diagnostic Sessions, line-level time filtering and anonymization are not part of this release. Raw logs may contain secrets; there is no automatic external transfer.
