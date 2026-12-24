# [Controls] Shell's `int` route constraint rejects a negative integer under `fa-IR`

**Affected source:** [`src/Controls/src/Core/Shell/RouteTemplate.cs`, `SatisfiesConstraint`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Controls/src/Core/Shell/RouteTemplate.cs#L324)

**Bug category:** Culture-sensitive URI parsing.

**Root cause:** The `int` branch calls `int.TryParse(value, out _)`, which uses `CurrentCulture`. The same URI segment can be accepted or rejected based on the caller's locale. The existing `SatisfiesConstraint_Int` test establishes that ASCII `-7` is intended to satisfy `:int`; the adjacent `double` branch explicitly uses invariant culture.

**Minimal reproduction:** Set `CultureInfo.CurrentCulture` to `InvariantCulture` and evaluate `RouteTemplate.SatisfiesConstraint("int", "-7")`; repeat with `CultureInfo.GetCultureInfo("fa-IR")`.

**Expected:** `true` in both cultures for the same signed ASCII integer URI segment. **Actual:** `true` under the invariant culture, then `false` under `fa-IR`.

**Unit test:** `Microsoft.Maui.Controls.Core.UnitTests.ShellRouteTemplatesTests.SatisfiesConstraint_IntAcceptsAsciiMinusAcrossCultures`

**Exact command** (from the audit worktree, reusing the Debug build from finding 003):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Controls/tests/Core.UnitTests/Controls.Core.UnitTests.csproj --configuration Debug --no-build -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Microsoft.Maui.Controls.Core.UnitTests.ShellRouteTemplatesTests.SatisfiesConstraint_IntAcceptsAsciiMinusAcrossCultures --report-trx --results-directory "$PWD/artifacts/audit-net11/16/integer-culture"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The invariant assertion passed; the `fa-IR` assertion reported `Expected: True`, `Actual: False`. [Local TRX](../../artifacts/audit-net11/16/integer-culture/Microsoft.Maui.Controls.Core.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "RouteTemplate SatisfiesConstraint culture" --limit 10`.

Prepared with AI assistance
