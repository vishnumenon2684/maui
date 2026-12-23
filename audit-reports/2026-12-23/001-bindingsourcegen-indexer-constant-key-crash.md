# [Binding SG] Generator crashes (CS8785) on indexer bindings with char/long/bool/double constant keys

- **Affected file / method:** `src/Controls/src/BindingSourceGen/AccessExpressionBuilder.cs` → `AccessExpressionBuilder.FormatIndexAccess` (index accepted by `PathParser.CreateIndexAccess`)
- **Bug category:** Boundary inputs / wrong type checks (an unsupported input reaches code generation instead of producing a diagnostic)
- **Upstream commit tested:** `0041e256c9f30d045a053a27ba9e5e145063dbe0` (dotnet/maui `main`)

## Root cause

`PathParser.CreateIndexAccess` accepts any compile-time constant as an indexer argument (`_semanticModel.GetConstantValue(...)`) and stores it unchanged in `IndexAccess.Index`. It pre-formats the value into `NamedArgumentExpression` only when the argument is named or the indexer has caller arguments. `FormatIndexAccess` then handles only `int`, `string` and `EnumIndex`, and throws `NotSupportedException("Unsupported index value: ...")` for anything else. The exception escapes the generator, so CS8785 drops the generator's entire output, not just this binding.

The same key works as a named argument: the existing test `GeneratedBindingReadsNamedIndexerOnceAndPreservesItsOverload` covers `key: 0L`. The positional form failing is therefore an inconsistency, not a deliberate restriction.

## Reproduction

```csharp
using System.Collections.Generic;
using Microsoft.Maui.Controls;
var label = new Label();
label.SetBinding(Label.TextProperty, static (Dictionary<char, string> d) => d['a']);
// also: Dictionary<long,string> d[5L], Dictionary<bool,string> d[true], Dictionary<double,string> d[1.5]
```

## Expected behavior

The generator emits `d['a']` (or `d[5L]`, etc.), as it already does for `int`/`string` keys and for named arguments. At minimum, it should report a normal binding-SG diagnostic and fall back for that one binding.

## Actual behavior

`warning CS8785: Generator 'BindingSourceGenerator' failed to generate source ... Exception was of type 'NotSupportedException' with message 'Unsupported index value: System.Char'` (and `System.Int64`, `System.Boolean`, `System.Double`). The generator produces no bindings for the compilation.

## Unit test and result

- **Test:** `BindingSourceGen.UnitTests.IntegrationTests.AuditIndexerWithNonIntOrStringConstantKey` (Theory: `char`/`'a'`, `long`/`5L`, `bool`/`true`, `double`/`1.5`)
- **Command:** `dotnet test src/Controls/tests/BindingSourceGen.UnitTests/Controls.BindingSourceGen.UnitTests.csproj --filter "FullyQualifiedName~AuditIndexerWithNonIntOrStringConstantKey"`
- **Result on `0041e256`:** 4/4 failed. Each case threw `NotSupportedException: Unsupported index value: System.{Char,Int64,Boolean,Double}` from `AccessExpressionBuilder.FormatIndexAccess` (AccessExpressionBuilder.cs:37).

## Possible duplicates

None found. Searched `gh search issues --repo dotnet/maui` for: "Unsupported index value", "AccessExpressionBuilder", "SetBinding indexer", "Binding.Create indexer", "CS8785 BindingSourceGenerator", "BindingSourceGen".

_Prepared with AI assistance._
