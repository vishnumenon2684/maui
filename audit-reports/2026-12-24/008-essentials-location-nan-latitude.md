# [Essentials] Location accepts NaN as a latitude

**Affected source:** [`src/Essentials/src/Types/Location.shared.cs`, `Location(double, double, DateTimeOffset)`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Essentials/src/Types/Location.shared.cs#L66)

**Bug category:** Boundary condition, non-finite coordinate validation.

**Root cause:** `Math.Abs(latitude) > 90` is false for `double.NaN`, so the constructor assigns the invalid latitude. The API documents the required interval as `[-90, 90]` and rejects out-of-range latitudes. This bug is in the latitude validation, independent of the longitude projection in finding 007.

**Minimal reproduction:** Call `new Location(double.NaN, 0, DateTimeOffset.UnixEpoch)`.

**Expected:** `ArgumentOutOfRangeException` for `latitude`, because NaN is not in the permitted interval. **Actual:** Construction succeeds without an exception.

**Unit test:** `Tests.Location_Tests.ConstructorRejectsNaNLatitude`

**Exact command** (from the audit worktree, reusing the Debug build from finding 006):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Essentials/test/UnitTests/Essentials.UnitTests.csproj --configuration Debug --no-build -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Tests.Location_Tests.ConstructorRejectsNaNLatitude --report-trx --results-directory "$PWD/artifacts/audit-net11/17/latitude-nan"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). xUnit reported `Assert.Throws() Failure: No exception was thrown`. [Local TRX](../../artifacts/audit-net11/17/latitude-nan/Microsoft.Maui.Essentials.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "Location latitude NaN" --limit 10`.

Prepared with AI assistance
