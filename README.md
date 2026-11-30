# Jellyfin Log Manager

An independent, administrator-only Jellyfin plugin project for selecting, copying and exporting server and FFmpeg logs. Initial target: **Jellyfin Server and Web 10.11.11**.

**Status: architecture and development planning. No installable plugin or release exists yet.** Audio Transcoding Control is not a dependency. No production server has been changed.

Planned assembly: `Jellyfin.Plugin.LogManager`. Initial implementation version: `0.1.0.0`, tag `v0.1.0`. One version sequence and one eventual catalog manifest; no separate release channels.

- [Architecture and security decisions](docs/architecture.md) (German)
- [Upstream research and license review](docs/research.md)
- [Development roadmap](docs/roadmap.md)
- [Prepared verification cases](tests/README.md)
- [Illustrative export manifest](docs/export-manifest.example.json)

The proposed first version uses its own native dashboard page, checkbox selection, latest 5/10/20 selection, filename/type/date filters, file sizes, combined copy and ZIP export. English and German are planned. Diagnostic Sessions and optional anonymization are separate later steps.

Original logs remain read-only. Exports are explicit local user actions, with no automatic external upload. Anonymization cannot be assumed to remove every secret from arbitrary free text.

## License

Original project material is licensed under **GPL-3.0-only**; see [LICENSE](LICENSE). Upstream projects were inspected, but no upstream implementation code was copied. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
