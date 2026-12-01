# Project boundaries

- Current published release: v0.1.1; approved dual-platform ZIPs unchanged. See docs/releases/v0.1.1.md for user-confirmed acceptance and compatibility limits. Earlier milestone restrictions below are historical and do not override the explicit publication authorization.

- M2 candidate: feature/m2-jellyfin12, version 0.1.1.0 on Jellyfin 10.11.11/net9 and 0.1.1.1 on 12.4.0/net10. Read docs/m2.0.md. Reuse SDK/server files from ATC read-only; never change ATC. No release, tag, public catalog update or main merge authorized in M2.
- Build with scripts/build-target.ps1 -JellyfinPlatform 10/12 -Test; package with scripts/package-target.py --platform 10/12. Root manifest stays published 0.1.0; M2 proposal is documentation only. Keep list refresh and export controllers separate and preserve export-start selection snapshots.

- This repository is independent of Audio Transcoding Control.
- M1 is implemented. Diagnostic Sessions and anonymization remain outside the current implementation scope.
- Target Jellyfin Server/Web 10.11.11. Do not imply support for newer versions without verification.
- Logs are read-only. Do not delete originals, change logging settings, revoke credentials or alter playback.
- Every data/export/session endpoint must enforce native administrator authorization.
- Do not commit real logs, credentials, authenticated URLs, personal identifiers or machine-specific paths.
- Use small synthetic fixtures and focused tests. No CI or large new test infrastructure by default.
- Keep one version sequence. No separate Stable/Preview/RC channels.
- Never modify or restart the productive server as part of development verification.
