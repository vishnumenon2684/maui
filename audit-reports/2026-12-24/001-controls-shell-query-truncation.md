# [Controls] Shell truncates query values containing an unescaped question mark

**Affected source:** [`src/Controls/src/Core/Shell/ShellUriHandler.cs`, `ConvertToStandardFormat`](https://github.com/dotnet/maui/blob/fd090873defe1e13dff6b2181cc4a15282157c4b/src/Controls/src/Core/Shell/ShellUriHandler.cs#L162)

**Bug category:** URI parsing, data truncation.

**Root cause:** The method splits the URI at every `?`, but reconstructs the query using only the second array element. The first `?` separates path from query; later `?` characters are valid query data ([RFC 3986 §3.4](https://www.rfc-editor.org/rfc/rfc3986#section-3.4)).

**Minimal reproduction:** Construct a default `Shell`, create a relative URI with `ShellUriHandler.CreateUri("//path?value=first?second")`, convert it using `ShellUriHandler.ConvertToStandardFormat(shell, request)`, and inspect `Query`.

**Expected:** `?value=first?second`. **Actual:** `?value=first`.

**Unit test:** `Microsoft.Maui.Controls.Core.UnitTests.ShellUriHandlerTests.ConvertToStandardFormatPreservesQuestionMarksInQueryValue`

**Exact command** (from the audit worktree):

```sh
env -u GH_TOKEN -u GITHUB_TOKEN -u COPILOT_GITHUB_TOKEN DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true ./.dotnet/dotnet test --project src/Controls/tests/Core.UnitTests/Controls.Core.UnitTests.csproj --configuration Debug -p:IncludeAndroidTargetFrameworks=false -p:IncludeIosTargetFrameworks=false -p:IncludeMacCatalystTargetFrameworks=false -p:IncludeWindowsTargetFrameworks=false -p:IncludeTizenTargetFrameworks=false --filter-method Microsoft.Maui.Controls.Core.UnitTests.ShellUriHandlerTests.ConvertToStandardFormatPreservesQuestionMarksInQueryValue --report-trx --results-directory "$PWD/artifacts/audit-net11/16/uri-query"
```

**Result:** MTP exit code `2`: 1 executed, 1 failed, 0 passed, 0 skipped (`net11.0`, arm64). The xUnit assertion reported `Expected: "?value=first?second"` and `Actual: "?value=first"`, differing at position 12. [Local TRX](../../artifacts/audit-net11/16/uri-query/Microsoft.Maui.Controls.Core.UnitTests_net11.0_arm64.trx).

**Tested upstream `net11` SHA:** `fd090873defe1e13dff6b2181cc4a15282157c4b`.

**Possible duplicate issue links:** None returned by `gh search issues --repo dotnet/maui "ShellUriHandler ConvertToStandardFormat" --limit 10`.

Prepared with AI assistance
