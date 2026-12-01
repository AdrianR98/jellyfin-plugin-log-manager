# Project boundaries

- Published baseline: v0.1.1, shared source for Jellyfin Server/Web 10.11.11/net9 (0.1.1.0) and 12.4.0/net10 (0.1.1.1). Existing GUID and one catalog/version sequence. Read docs/README.md, docs/development.md and docs/compatibility.md. Only current documentation is retained.
- This repository is independent of Audio Transcoding Control. Reusing an existing SDK/server from its ignored local environment is read-only; never change ATC as part of Log Manager work.
- Logs are read-only. Do not delete originals, change logging settings, revoke credentials or alter playback. Diagnostic Sessions, anonymization, live tail/viewer and automatic deletion are not implemented.
- Every data/export endpoint must enforce native administrator authorization and authenticated owner isolation. Preserve opaque bounded references, safe handle/path validation, snapshot/streaming semantics, ZIP integrity manifest and server/browser limits.
- Keep list refresh and export controllers separate, single-flight lifecycle handling and export-start selection/filter snapshots. Do not silently reselect expired IDs or match replacements by filename. Preserve cancellation cleanup and status ownership.
- Do not commit real logs, credentials, authenticated URLs, personal identifiers or machine-specific paths. Use small synthetic fixtures; keep private laboratory data and artifacts ignored under .local/ or work/.
- Use scripts/build-target.ps1 -JellyfinPlatform 10/12 -Test and scripts/package-target.py --platform 10/12 as documented in docs/development.md. Both target builds use common tests (28 passed per platform for this release). Retired M1 helpers are removed; current focused UI scenarios remain under scripts/.
- Windows native runtime is verified on both pinned versions. Linux adapter tests are narrower than a full Linux server/browser runtime; do not overstate OS/version coverage. Other systems fail closed.
- No broad test campaigns, CI or new test infrastructure by default. Never modify/restart a productive server without explicit authorization. Validate owned process paths/arguments and stop isolated instances after work.
- No release, tag, catalog update, approved artifact replacement or changes to another project unless explicitly authorized by the current task. Documentation-only work must leave functional source, binaries, versions and manifest.json unchanged. Keep one version sequence; no separate public release channels.
- Use squash merges for future pull requests. Preserve existing history and release tags; no history reset or force-push.
