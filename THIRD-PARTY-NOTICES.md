# Third-party notices

Original project code/documents are **GPL-3.0-only**; see [LICENSE](LICENSE). No third-party plugin/web implementation was copied. The standard GNU license text is a license document, not a copied plugin implementation. The icon is an original project asset.

Published ZIPs contain only the own plugin assembly/embedded dashboard, license/notices, package/native metadata and icon. No additional external runtime dependency is bundled. Jellyfin host assemblies, .NET/ASP.NET Core, test packages, analyzers, PDBs, private configuration and logs are excluded.

`Jellyfin.Controller` and `Jellyfin.Model` references are pinned to 10.11.11 or 12.4.0 by target and excluded from runtime copy; their NuGet license metadata declares GPL-3.0-only. The inspected [10.11.11 server source-root license](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/LICENSE) and web source-root licenses use GPL Version 2. Source-root and package declarations are not treated as interchangeable grants for every file.

Framework/test packages use their respective GPL, MIT, Apache-2.0 or BSD notices; none of their binaries are redistributed by this plugin. Current resolved versions, integrity hashes and transitive dependencies remain in project files and target-specific NuGet lockfiles. Before incorporating third-party implementation or changing distributed files, review its specific notices and source-distribution obligations. The earlier inspection of Helper, ObnoxiousLogs, Log Settings and File Transformation resulted in no code adoption and no runtime dependency on those plugins.
