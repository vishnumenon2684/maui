# [Controls] ShellNavigationState loses the query when trimming generated route segments

**Affected source:** [`src/Controls/src/Core/Shell/ShellNavigationState.cs`, `TrimDownImplicitAndDefaultPaths`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Controls/src/Core/Shell/ShellNavigationState.cs#L77)

**Bug category:** URI parsing, data truncation.

**Root cause:** The method splits the entire URI string into route parts without first separating the query. The suffix `?x=1` remains attached to the `D_FAULT_TEST` segment and is discarded when that generated segment is removed.

**Minimal reproduction:** Construct `new ShellNavigationState("//test/IMPL_TEST/D_FAULT_TEST?x=1")` and read `Location.OriginalString`. The existing tests establish that the generated `IMPL_TEST` and `D_FAULT_TEST` path segments are omitted from the public location. The query is not part of either path segment, so the same trimming should preserve it.

**Expected:** `//test?x=1`. **Actual:** `//test`.

**Unit test:** `Microsoft.Maui.Controls.Core.UnitTests.ShellNavigationStateTests.LocationPreservesQueryWhenTrimmingImplicitRoutes`

**Exact command** (from the audit worktree, reusing the Debug build from finding 001):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Controls/tests/Core.UnitTests/Controls.Core.UnitTests.csproj --configuration Debug --no-build -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Microsoft.Maui.Controls.Core.UnitTests.ShellNavigationStateTests.LocationPreservesQueryWhenTrimmingImplicitRoutes --report-trx --results-directory "$PWD/artifacts/audit-net11/16/state-query"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The xUnit assertion reported `Expected: "//test?x=1"` and `Actual: "//test"`, differing at position 6. [Local TRX](../../artifacts/audit-net11/16/state-query/Microsoft.Maui.Controls.Core.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "ShellNavigationState TrimDownImplicitAndDefaultPaths" --limit 10`.

Prepared with AI assistance
