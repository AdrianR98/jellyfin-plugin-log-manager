# Research sources and licensing

No third-party plugin/web implementation code was copied. The release ZIP contains only this plugin's assembly, its own package metadata and these notices/license. The GNU license text in `LICENSE` is the standard license document, not a copied plugin implementation.

## M1 dependency review

Direct host references `Jellyfin.Controller` and `Jellyfin.Model` are pinned to **10.11.11** and excluded from runtime copy. Their NuGet license metadata declares **GPL-3.0-only**; the source-root license texts reviewed below are recorded separately, without treating them as interchangeable grants for every file. .NET/ASP.NET Core are provided by the host.

The locked host-reference and test-only package inventory is in [docs/dependencies.json](docs/dependencies.json). MIT, Apache-2.0, BSD-3-Clause and GPL-3.0-only declarations and package-contained license files were reviewed. Older .NET and xUnit abstraction packages retain legacy license URLs in their metadata; no binaries from these packages are redistributed. No additional external runtime package is bundled. Test SDK/xUnit and their dependencies never enter the plugin ZIP. Package allowlisting verifies that no host DLL, analyzer, PDB, test fixture or local configuration is shipped.

## Research sources

Inspected upstream license files:

| Project | Pinned license text |
|---|---|
| Jellyfin Helper | [GNU GPL v3](https://github.com/JellyPlugins/jellyfin-helper/blob/952f1ceef89fca6bba6c755beb4675c7091f1c46/LICENSE) |
| ObnoxiousLogs | [GNU GPL v3](https://github.com/obnoxiousmods/obnoxiousLogs/blob/dbcbcef518412210a46115f1547750f24c46a309/LICENSE) |
| Jellyfin Log Settings | [GNU GPL v3](https://github.com/lyarenei/jellyfin-plugin-logsettings/blob/c4c2aebd1fae629373b6af785db10f9b8a92466c/LICENSE) |
| File Transformation | [GNU GPL v3](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation/blob/2dd4279bc7aedd082de0639278f9142ead229a52/LICENSE) |
| Jellyfin Server 10.11.11 | [GNU GPL v2](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/LICENSE) |
| Jellyfin Web 10.11.11 | [GNU GPL v2](https://github.com/jellyfin/jellyfin-web/blob/35c0793ece3adbd247eab290ae1effab851f3d37/LICENSE) |
| Jellyfin Web 12.4 comparison | [GNU GPL v2](https://github.com/jellyfin/jellyfin-web/blob/0a580ce8df89282dfd120b6d5efb8e106da23bd5/LICENSE) |

These labels describe the inspected source-root license documents. They do not establish an `-or-later` grant for every upstream file. Before copying any implementation, check its specific notices, dependencies, compatibility and source-distribution obligations. Refresh the locked dependency inventory when dependencies change.
