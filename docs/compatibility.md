# Compatibility

Current release: [v0.1.1](https://github.com/AdrianR98/jellyfin-plugin-log-manager/releases/tag/v0.1.1). The existing GUID and repository URL are unchanged.

| Jellyfin Server/Web | Plugin | Framework |
|---|---|---|
| 10.11.11 | 0.1.1.0 | net9.0 |
| 12.4.0 | 0.1.1.1 | net10.0 |

The native catalog filters by minimum targetAbi and descending numeric version. 10.11.11 excludes the net10 build; 12.4.0 selects the higher fourth component. This does not certify other server versions. Install the matching package; do not copy host DLLs into a plugin folder.

Windows native loading, configuration retention, dashboard/API integration and catalog selection were checked on both targets. The released source passed 28 automated tests per target, with no build warnings/errors. Published ZIPs and sidecars are retained unchanged on GitHub.

## Practical acceptance

On 2026-12-01 the user confirmed the scoped Windows/Jellyfin-12 setup: Fire TV Stick 4K Plus with Jellyfin Android TV, XGIMI Titan Noir Max and Sony STR-DH520. This is user-confirmed acceptance, not universal hardware certification.

Live refresh, selection retention and ZIP export were confirmed; combined text export was also used. The HTTP clipboard/download fallback and focused failure/lifecycle checks were verified separately.

Linux handle-adapter tests covered statx/procfs identity, symlink rejection, rotation, append and truncation; a complete Linux Jellyfin server/browser runtime has not been verified. Other operating systems fail closed. Raw exports are not anonymized. See [export and browser limits](user-guide.md#limits-and-behavior).
