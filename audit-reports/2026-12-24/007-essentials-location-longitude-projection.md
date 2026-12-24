# [Essentials] Location rejects longitude 181 instead of projecting it to -179

**Affected source:** [`src/Essentials/src/Types/Location.shared.cs`, `Location(double, double, DateTimeOffset)`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Essentials/src/Types/Location.shared.cs#L66)

**Bug category:** Boundary condition, missing longitude normalization.

**Root cause:** The constructor throws when `Math.Abs(longitude) > 180` instead of projecting a finite longitude modulo 360 degrees. Its XML contract explicitly distinguishes latitude, which must be in range, from longitude, which will be projected to `(-180, 180]`.

**Minimal reproduction:** Construct `new Location(0, 181, DateTimeOffset.UnixEpoch)` and read `Longitude`.

**Expected:** Construction succeeds with `Longitude == -179` (`181 - 360`). **Actual:** Construction throws `ArgumentOutOfRangeException` for `longitude`.

**Unit test:** `Tests.Location_Tests.ConstructorWrapsLongitudeIntoDocumentedRange`

**Exact command** (from the audit worktree, reusing the Debug build from finding 006):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Essentials/test/UnitTests/Essentials.UnitTests.csproj --configuration Debug --no-build -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Tests.Location_Tests.ConstructorWrapsLongitudeIntoDocumentedRange --report-trx --results-directory "$PWD/artifacts/audit-net11/17/longitude-wrap"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The test failed on the `ArgumentOutOfRangeException` at `Location.shared.cs:76` before a `Location` was returned. [Local TRX](../../artifacts/audit-net11/17/longitude-wrap/Microsoft.Maui.Essentials.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "Location longitude projected out of range" --limit 10`.

Prepared with AI assistance
