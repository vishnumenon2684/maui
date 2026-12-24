# [Essentials] VersionTracking reports the wrong first-installed version after a downgrade

**Affected source:** [`src/Essentials/src/VersionTracking/VersionTracking.shared.cs`, `InitVersionTracking` and `FirstInstalledVersion`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Essentials/src/VersionTracking/VersionTracking.shared.cs#L234)

**Bug category:** Persistent state, history ordering.

**Root cause:** `InitVersionTracking` removes and re-appends a version when that version is installed again. `FirstInstalledVersion` reads the first entry of this recency-ordered list, so re-installing the original version changes the value that is documented as the first version installed on the device.

**Minimal reproduction:** With one unchanged package name and shared in-memory `IPreferences`, create a fresh `VersionTrackingImplementation` for each of three launches: version/build `1.0`/`100`, `2.0`/`200`, then `1.0`/`100`. Read `FirstInstalledVersion` on the final launch.

**Expected:** `1.0`. **Actual:** `2.0`. `PreviousVersion` correctly reads `2.0` on the same launch.

**Unit test:** `Tests.VersionTracking_Tests.FirstInstalledVersionSurvivesDowngradeToOriginalVersion`

**Exact command** (from the audit worktree, reusing the Debug build from finding 006):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Essentials/test/UnitTests/Essentials.UnitTests.csproj --configuration Debug --no-build -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Tests.VersionTracking_Tests.FirstInstalledVersionSurvivesDowngradeToOriginalVersion --report-trx --results-directory "$PWD/artifacts/audit-net11/17/version-downgrade"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The previous-version assertion passed; the first-installed assertion reported `Expected: "1.0"` and `Actual: "2.0"`. [Local TRX](../../artifacts/audit-net11/17/version-downgrade/Microsoft.Maui.Essentials.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "VersionTracking FirstInstalledVersion downgrade" --limit 10`.

Prepared with AI assistance
