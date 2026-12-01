# Development and packaging

Use the repository root in PowerShell. These commands are for developers; users install from the [plugin catalog](../README.md#installation). Never use productive server data for a test instance.

## Jellyfin 10.11.11 / net9.0

Use the pinned .NET 9 SDK and the shared build/test script:

```powershell
./scripts/build-target.ps1 -JellyfinPlatform 10 -Test
python scripts/package-target.py --platform 10 --output ./work/packages10
```

## Jellyfin 12.4.0 / net10.0

Supply an existing local SDK 10.0.404. Replace the example path with its directory. The script creates an isolated SDK selection context; it does not install or start a server. Without `-SdkDirectory`, the existing sibling ATC local SDK is used read-only when available.

```powershell
./scripts/build-target.ps1 -JellyfinPlatform 12 -Test -SdkDirectory "C:\Tools\dotnet10"
python scripts/package-target.py --platform 12 --output ./work/packages12
```

The source/tests are shared, with separate target lock/intermediate/output paths. Build without `-Test` when tests are not required. The published corrected source passed 28 tests per target; see [review evidence](m2-review.md). No build or test campaign was repeated for documentation cleanup.

## Packaging

Each ZIP contains the plugin DLL (embedded dashboard), `LICENSE`, `THIRD-PARTY-NOTICES.md`, `package-manifest.json`, `meta.json` and `log-manager.png`. Host/development DLLs, PDBs, private configuration, credentials and logs are excluded.

The packager checks the actual assembly name, version and framework without loading the candidate code; missing/stale DLLs, foreign DLLs and existing ZIPs are rejected. It writes SHA256/MD5 sidecars and a target checksum report, **without modifying the public manifest**. MD5 is the native catalog checksum. Approved published ZIPs must not be rebuilt or replaced for documentation work.

`scripts/package.py` and the M1 runtime/UI scripts are historical. The former can update the manifest and must not be used as the current dual-platform packager. `verify-ui.js` expects the removed Reload control. Current focused CLI scenarios and their fixture assumptions are documented in [M2 verification](m2.0.md), [review corrections](m2-review.md) and [tests](../tests/README.md); they are not production procedures.

## Architecture and evidence

[Architecture](architecture.md) retains the M1 design and future Diagnostic Session/anonymization proposals. [M2 integration](m2.0.md) and [review corrections](m2-review.md) describe the released dual-platform implementation. Windows native checks cover 10.11.11 and 12.4.0; Linux adapter tests are not full Linux server/browser acceptance. No CI or new browser-test framework is required.
