# [Controls] Shell route template parser treats a colon inside a default value as a constraint

**Affected source:** [`src/Controls/src/Core/Shell/RouteTemplate.cs`, `Parse`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Controls/src/Core/Shell/RouteTemplate.cs#L128)

**Bug category:** Route-template parsing, incorrect delimiter position.

**Root cause:** `Parse` searches the entire parameter token for `:` before handling `=`, with no check that `:` precedes the default delimiter. In `sku=urn:part`, the colon is part of the default string, but the parser attempts to validate `part` as a constraint. Existing tests cover the `{name=default}` and `{name:int=default}` forms. `:` is also permitted inside a URI path segment by [RFC 3986 §3.3](https://www.rfc-editor.org/rfc/rfc3986#section-3.3).

**Minimal reproduction:** Call `RouteTemplate.Parse("product/{sku=urn:part}", out var error)` and inspect `error` and the second segment's default.

**Expected:** A parsed unconstrained `sku` segment with default `urn:part`; no error. **Actual:** Parsing fails because the route template constraint `:part` is not recognized.

**Unit test:** `Microsoft.Maui.Controls.Core.UnitTests.ShellRouteTemplatesTests.Parse_DefaultValueCanContainColon`

**Exact command** (from the audit worktree):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Controls/tests/Core.UnitTests/Controls.Core.UnitTests.csproj --configuration Debug -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Microsoft.Maui.Controls.Core.UnitTests.ShellRouteTemplatesTests.Parse_DefaultValueCanContainColon --report-trx --results-directory "$PWD/artifacts/audit-net11/16/default-colon"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). `Assert.Null(error)` failed on the unrecognized-constraint error. [Local TRX](../../artifacts/audit-net11/16/default-colon/Microsoft.Maui.Controls.Core.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "RouteTemplate Parse default value colon" --limit 10`.

Prepared with AI assistance
