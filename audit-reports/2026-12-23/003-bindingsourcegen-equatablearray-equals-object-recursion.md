# [Binding SG] EquatableArray<T>.Equals(object) recurses infinitely (stack overflow)

- **Affected file / method:** `src/Controls/src/BindingSourceGen/EquatableArray.cs` → `EquatableArray<T>.Equals(object? obj)`
- **Bug category:** Equals/GetHashCode contract violation (wrong overload resolution)
- **Upstream commit tested:** `0041e256c9f30d045a053a27ba9e5e145063dbe0` (dotnet/maui `main`)

## Root cause

```csharp
public override bool Equals(object? obj) => obj is EquatableArray<T> array && Equals(this, array);
```

The struct has no two-argument `Equals`, so `Equals(this, array)` binds to the static `object.Equals(object, object)`. That method boxes both values, fails the reference check, then calls `objA.Equals(objB)`, which is this override again, so the call recurses forever. The intended call is `Equals(array)` (the `IEquatable<EquatableArray<T>>` overload).

**Impact:** generator records compare through `EqualityComparer<T>.Default`, which uses the `IEquatable` path, so the incremental pipeline is not affected today. Any comparison through `object` crashes the compiler or generator process with an uncatchable `StackOverflowException`. Examples include boxed values, non-generic collections, `object.Equals(a, b)` and some assertion libraries. This is a latent bug with low current reachability.

## Reproduction

```csharp
object boxed = new EquatableArray<int>([1, 2, 3]);
boxed.Equals(new EquatableArray<int>([1, 2, 3])); // stack overflow
```

## Expected behavior

The call returns `true` (sequence equality), the same as the `IEquatable` overload.

## Actual behavior

The process terminates: `Stack overflow. Repeated 19241 times: at Microsoft.Maui.Controls.BindingSourceGen.EquatableArray`1[[System.Int32]].Equals(System.Object)`. The test host exits with code 134.

## Unit test and result

- **Test:** `BindingSourceGen.UnitTests.EquatableArrayTests.AuditObjectEqualsComparesBoxedArrays`
- **Command:** `dotnet test src/Controls/tests/BindingSourceGen.UnitTests/Controls.BindingSourceGen.UnitTests.csproj --filter "FullyQualifiedName~AuditObjectEqualsComparesBoxedArrays"`
- **Result on `0041e256`:** The test host crashed with a stack overflow (exit code 134). Because this crashes the whole test run, run the test only in isolation.

## Possible duplicates

None found. Searched `gh search issues --repo dotnet/maui` for: "EquatableArray", "EquatableArray Equals stack overflow". The file says it was copied from the CommunityToolkit.Mvvm helper; before filing, check whether the current upstream copy contains the same line.

_Prepared with AI assistance._
