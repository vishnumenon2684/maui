# [Essentials] Form-encoded spaces stay as plus signs in query parameter names

**Affected source:** [`src/Essentials/src/Types/Shared/WebUtils.shared.cs`, `UnpackParameters`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Essentials/src/Types/Shared/WebUtils.shared.cs#L69)

**Bug category:** Parsing and URL form round-trip.

**Root cause:** `UnpackParameters` translates `+` to a space in the value but only percent-decodes the name. The [`application/x-www-form-urlencoded` parser](https://url.spec.whatwg.org/#concept-urlencoded-parser) replaces `+` in both the name and value before percent decoding.

**Minimal reproduction:** Call `WebUtils.ParseQueryString(new Uri("https://example.com/?display+name=New+York"))` and look up the decoded name.

**Expected:** The dictionary has key `display name` with value `New York`. **Actual:** The key is `display+name`; a lookup of the original name misses it.

**Unit test:** `Tests.WebUtils_Tests.ParseQueryStringDecodesFormSpacesInParameterNames`

**Exact command** (from the audit worktree, reusing the Debug build from finding 006):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Essentials/test/UnitTests/Essentials.UnitTests.csproj --configuration Debug --no-build -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Tests.WebUtils_Tests.ParseQueryStringDecodesFormSpacesInParameterNames --report-trx --results-directory "$PWD/artifacts/audit-net11/17/query-name-space"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). xUnit reported `Collection: ["display+name"]` and `Not found: "display name"`. [Local TRX](../../artifacts/audit-net11/17/query-name-space/Microsoft.Maui.Essentials.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "WebUtils UnpackParameters plus parameter name" --limit 10`.

Prepared with AI assistance
