# [Controls] Shell converts an encoded plus in a path parameter into a space

**Affected source:** [`src/Controls/src/Core/Shell/ShellContent.cs`, `ApplyQueryAttributes`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Controls/src/Core/Shell/ShellContent.cs#L754)

**Bug category:** URI decoding, escaping and data corruption.

**Root cause:** `RouteRequestBuilder` decodes the captured path segment with `Uri.UnescapeDataString`; `ShellNavigationManager` passes that decoded value along as an ordinary parameter. `ApplyQueryAttributes` then applies `WebUtility.UrlDecode` when assigning a string `[QueryProperty]`. That second, form-style decoder misinterprets the literal `+` as a space. The [route-template spec, §6.1](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/docs/specs/shell-route-templates.md#61-encoding) specifies decoding the captured URI segment with `Uri.UnescapeDataString`.

**Minimal reproduction:** Register `product/{sku}` for a page whose string `Sku` has `[QueryProperty(nameof(Sku), "sku")]` on its class. Give the Shell a `main/products` route, navigate to `//main/products/product/seed%2Btomato`, and read the destination page's `Sku`.

**Expected:** `seed+tomato`. **Actual:** `seed tomato`.

**Unit test:** `Microsoft.Maui.Controls.Core.UnitTests.ShellRouteTemplatesTests.UrlEncodedPathParameter_PreservesLiteralPlus`

**Exact command** (from the audit worktree):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Controls/tests/Core.UnitTests/Controls.Core.UnitTests.csproj --configuration Debug -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Microsoft.Maui.Controls.Core.UnitTests.ShellRouteTemplatesTests.UrlEncodedPathParameter_PreservesLiteralPlus --report-trx --results-directory "$PWD/artifacts/audit-net11/16/path-plus"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The destination page was instantiated; its `Sku` assertion differed at position 4, `+` versus space. [Local TRX](../../artifacts/audit-net11/16/path-plus/Microsoft.Maui.Controls.Core.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "ShellContent ApplyQueryAttributes path parameter double decode" --limit 10`.

Prepared with AI assistance
