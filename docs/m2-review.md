# M2 cumulative review corrections

Published as [v0.1.1](releases/v0.1.1.md). The approved ZIPs are unchanged; this document preserves earlier investigation/review evidence.
2026-12-01. Historical pre-publication review evidence for the unchanged released binaries. Source correction commit: `f96c1350798d7e25211a7427431b7e30fc6c6e47`. Existing target versions, GUID and root catalog remain unchanged. The final documentation commit is separate; these packages belong to this reviewed source candidate.

| Finding | Outcome | Correction and focused evidence |
|---|---|---|
| JLM-01 | Confirmed / corrected | `Web/configPage.html`: picker, createWritable, pre-request check, streaming and cleanup share one try/catch/finally. Errors abort the owned request; writer abort errors cannot retain busy/controller/timer. Cancellation is checked before ZIP finalization. Browser regressions cover dialog cancel, create error, rejected abort, departure during picker/create, pre-HTTP and in-flight cancellation; cancelled writers never close successfully. |
| JLM-02 | Confirmed limited inconsistencies / corrected | Same page: retain status key/values/error/source and retranslate it rather than replacing it with Ready. Refresh recovery clears refresh-owned errors only. Live refresh stays separate from export status. Browser checks cover initial-refresh recovery, export success/error across refresh/language changes, failed-refresh list/selection retention. No broader status architecture added. |
| JLM-03 | Corrected | Same page EN/DE single-file labels: Download ZIP / ZIP herunterladen. Existing protected ZIP plus integrity manifest preserved. |
| JLM-04 | Confirmed / corrected | `docs/m2.0.md`, `docs/evidence/m2-verification.json`: published v0.1.0 baseline is 4d833bf9e93e898ed52964aa13f191f93cf85eed, not the later main development commit. |
| JLM-05 | Confirmed / corrected | `scripts/package-target.py`, `scripts/AssemblyMetadata`: PE metadata-only check of actual name/version/framework before ZIP creation; reject missing/stale DLL and foreign dependency DLLs. New `verify-package-target.py` substitutes wrong-platform and old-version DLLs, confirms no ZIP, and restores original bytes/timestamps in finally. Both negative cases passed. No plugin runtime dependency. |
| JLM-06 | Confirmed / corrected | Same page: remove no-longer-offered selected references conservatively and show a persistent, localized selection-change count, explicitly acknowledging an incomplete catalog. Never infer deletion, select by filename, revive old references or alter export-start snapshots. Browser verifies catalog-limited/unavailable case and same-name replacement remains unselected; existing server/export snapshot tests retained. |
| JLM-07 | Confirmed / corrected | Same page: expired/unavailable guidance now says wait for automatic refresh, review selection and retry in EN/DE. Removed obsolete Reload translation keys. Native reason-code names remain unchanged. |

## Final verification

- **28/28 automated tests passed per target**, Release builds: **0 warnings / 0 errors**. Existing SDKs, laboratories and fixtures reused. No broad matrices repeated.
- Both final packages loaded Active on isolated 10.11.11 / 12.4.0; configuration bytes preserved, package contents, actual assembly/framework and DLL/ZIP hashes checked. Own processes validated by executable path/arguments and server ID before native shutdown; all stopped.
- Focused actual embedded-page Edge tests used synthetic catalog/HTTP failures and secure-picker stubs. Native plugin/API/page/image/single-file ZIP smoke passed both targets. Clipboard/browser matrix, Linux runtime and full native catalog ordering checks were not repeated; prior evidence remains separately scoped. The final embedded HTML was rebuilt after browser checks; C# suite was not redundantly rerun for HTML-only adjustments.

## Final local packages

Directory: `work/m2-review-final/`. Existing older packages were not overwritten. Six entries only: plugin DLL, license/notices, native icon and two metadata files; no host/development DLLs.

| Assembly / framework | ZIP | SHA256 | MD5 |
|---|---|---|---|
| 0.1.1.0 / net9.0 | `Jellyfin.Plugin.LogManager-0.1.1-jellyfin-10.11.11.zip` | `337668bc45f3104921cbf92b9dc5e8353b0994785182e4bde15e4ec91ae30c80` | `b3651c6ff1c6561b31f6d97b762123a9` |
| 0.1.1.1 / net10.0 | `Jellyfin.Plugin.LogManager-0.1.1-jellyfin-12.4.0.zip` | `312f2b3160aad0c5713f7f51f3253345764432a2e0f95cddd2996621833b4615` | `e614352a3a300b8dd8965cb74c498db6` |

[Sanitized verification and DLL hashes](evidence/m2-review-verification.json). [Inactive manifest proposal](evidence/m2-manifest-proposal.json) now uses the new MD5 values; older entries retained. At that historical review stage future asset URLs were not asserted publicly reachable; current public verification is recorded in the release notes.

At the review stage there was no release, tag, main merge or public catalog activation. No productive service/data/configuration changes. No fundamental blocker remains. Hardware acceptance was subsequently confirmed by the user in the scoped setup; see the publication notes above.
