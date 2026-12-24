# [Essentials] Copying a Location replaces its measurement timestamp

**Affected source:** [`src/Essentials/src/Types/Location.shared.cs`, `Location(Location)`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Essentials/src/Types/Location.shared.cs#L99)

**Bug category:** Incomplete copy, loss of measurement data.

**Root cause:** The constructor documented as cloning an existing location copies its coordinates and other measurement fields, but assigns `DateTime.UtcNow` to `Timestamp` rather than copying `point.Timestamp`. `Timestamp` describes the original location fix, not the operation that copies it.

**Minimal reproduction:** Construct `new Location(23, 45, DateTimeOffset.UnixEpoch)`, pass it to `new Location(original)`, and compare their timestamps.

**Expected:** `1970-01-01T00:00:00.0000000+00:00`. **Actual:** The current time, `2026-12-24T05:36:51.7583330+00:00` in this run.

**Unit test:** `Tests.Location_Tests.CopyConstructorPreservesFixTimestamp`

**Exact command** (from the audit worktree):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Essentials/test/UnitTests/Essentials.UnitTests.csproj --configuration Debug -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Tests.Location_Tests.CopyConstructorPreservesFixTimestamp --report-trx --results-directory "$PWD/artifacts/audit-net11/17/location-copy"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The timestamp equality assertion failed with the two values above. [Local TRX](../../artifacts/audit-net11/17/location-copy/Microsoft.Maui.Essentials.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "Location copy constructor Timestamp" --limit 10`.

Prepared with AI assistance
