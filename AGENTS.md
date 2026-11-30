# Project boundaries

- This repository is independent of Audio Transcoding Control.
- M1 is implemented. Diagnostic Sessions and anonymization remain outside the current implementation scope.
- Target Jellyfin Server/Web 10.11.11. Do not imply support for newer versions without verification.
- Logs are read-only. Do not delete originals, change logging settings, revoke credentials or alter playback.
- Every data/export/session endpoint must enforce native administrator authorization.
- Do not commit real logs, credentials, authenticated URLs, personal identifiers or machine-specific paths.
- Use small synthetic fixtures and focused tests. No CI or large new test infrastructure by default.
- Keep one version sequence. No separate Stable/Preview/RC channels.
- Never modify or restart the productive server as part of development verification.
