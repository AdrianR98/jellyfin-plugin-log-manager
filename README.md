<img src="assets/log-manager.png" width="64" height="64" alt="Jellyfin Log Manager icon">

# Jellyfin Log Manager

[![Latest release](https://img.shields.io/github/v/release/AdrianR98/jellyfin-plugin-log-manager)](https://github.com/AdrianR98/jellyfin-plugin-log-manager/releases/latest)
[![License](https://img.shields.io/github/license/AdrianR98/jellyfin-plugin-log-manager)](LICENSE)

Browse, filter, copy and export Jellyfin server and FFmpeg logs directly from the dashboard.

## Features

- Automatic log-list refresh with selection retention.
- Filename, type and date filters, multiple selection and file-size totals.
- Latest 5/10/20 and Today/Yesterday selection.
- Combined clipboard export, individual file copy and ZIP export.
- ZIP integrity manifest with per-file SHA256 and completeness information.
- Administrator-only, read-only access to original logs.
- English and German interface.

## Compatibility

| Jellyfin Server and Web | Plugin version | Runtime |
|---|---|---|
| 10.11.11 | 0.1.1.0 | .NET 9 |
| 12.4.0 | 0.1.1.1 | .NET 10 |

The catalog selects the compatible package. Native Windows runtime is verified on both versions. Linux file-access tests cover specific safeguards; a complete Linux Jellyfin runtime has not been verified. Other server versions are not certified.

## Installation

1. In Jellyfin, open **Dashboard → Plugins → Repositories** and add:

   ```text
   https://raw.githubusercontent.com/AdrianR98/jellyfin-plugin-log-manager/main/manifest.json
   ```

2. Find **Jellyfin Log Manager** in the catalog, install it and restart Jellyfin when prompted.
3. Open **Jellyfin Log Manager** under Plugins in the dashboard sidebar, signed in as an administrator.

## Usage

Filter the list, select files with checkboxes or a quick-selection button, then choose **Copy selected logs** or **Download ZIP**. Each file also has its own action menu; single-file downloads are ZIPs with an integrity manifest.

The list refreshes automatically while the page is visible. New files are not selected automatically. If selected references become unavailable, review the warning and selection before retrying. Exports keep the selection captured when they start.

On HTTP, use the selectable text and **Ctrl+C** if clipboard access is unavailable. See the [usage and export guide](docs/user-guide.md) for limits, filtering and incomplete exports.

## Important limits

- **Raw logs can contain credentials and personal information. No automatic anonymization is performed.** Review exports before sharing them.
- Copy responses are limited to **8 MiB**; the HTTP/browser ZIP fallback is limited to **64 MiB**. A supported secure file picker can stream larger archives within server limits.
- Original logs are never modified or deleted. Active writes and rotation can affect an export; inspect `export-manifest.json` for completeness and errors.
- Date filters select files by modification time, not individual log lines. Diagnostic Sessions and an integrated log viewer are not included.

## Documentation

[Documentation index](docs/README.md) · [Changelog](CHANGELOG.md) · [Roadmap](docs/roadmap.md)

## License

[GPL-3.0-only](LICENSE). See [third-party notices](THIRD-PARTY-NOTICES.md) for attribution and dependency information.
