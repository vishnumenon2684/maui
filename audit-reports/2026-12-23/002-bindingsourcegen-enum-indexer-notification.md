# [Binding SG] Enum-keyed indexer bindings listen for "Item[0]" instead of "Item[EnumName]" and miss change notifications

- **Affected file / method:** `src/Controls/src/BindingSourceGen/PathParser.cs` → `PathParser.CreateIndexAccess` (`EnumIndex.NotificationValue`), consumed by `IndexAccess.PropertyName` and `BindingCodeWriter.GetListenerPositions`
- **Bug category:** Round-trip loss / wrong value formatting (an enum value is rendered as its underlying number)
- **Upstream commit tested:** `0041e256c9f30d045a053a27ba9e5e145063dbe0` (dotnet/maui `main`)

## Root cause

For an enum indexer argument, `GetConstantValue` returns the enum's underlying numeric value (for example, boxed `0`), and the code sets `NotificationValue = indexValue.ToString()` → `"0"`. `IndexAccess.PropertyName` becomes `"Item[0]"`, so the generated subscriber calls `listeners.Listen(source, "Item[0]")`.

The runtime reflection binding (`BindingExpression...MatchesIndexedPropertyName`) matches `Item[<path content>]`, which is `"Item[Child]"` for `new Binding("[Child]")`. User code that raises `$"Item[{key}]"` also produces `"Item[Child]"`. As a result, the generated binding and the reflection binding observe different notification names for the same indexer. `EnumIndex`/`NotificationValue` was introduced in dotnet/maui#41793.

## Reproduction

```csharp
public enum Key { Child, Other }
public class Node : INotifyPropertyChanged
{
    string _value = "initial";
    public event PropertyChangedEventHandler? PropertyChanged;
    public string this[Key key] => _value;
    public void Update(Key key, string value)
    {
        _value = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs($"Item[{key}]")); // "Item[Child]"
    }
}

var source = new Node();
var generated = new Label { BindingContext = source };
generated.SetBinding(Label.TextProperty, static (Node n) => n[Key.Child]);
var reflection = new Label { BindingContext = source };
reflection.SetBinding(Label.TextProperty, new Binding("[Child]"));
source.Update(Key.Child, "updated");
// reflection.Text == "updated", generated.Text == "initial"
```

## Expected behavior

The source-generated binding reacts to the same `"Item[Child]"` notification as the reflection binding by listening on the enum member name, so `generated.Text` becomes `"updated"`.

## Actual behavior

The generated subscriber listens only on `"Item"` and `"Item[0]"`, so `generated.Text` stays `"initial"` while `reflection.Text` is `"updated"`. Generated code (dumped during the investigation):

```csharp
listeners.Listen(source, "Item");
listeners.Listen(source, "Item[0]");
```

## Unit test and result

- **Test:** `BindingSourceGen.UnitTests.MethodCallTests.AuditEnumIndexerNotificationMatchesReflectionBinding`
- **Command:** `dotnet test src/Controls/tests/BindingSourceGen.UnitTests/Controls.BindingSourceGen.UnitTests.csproj --filter "FullyQualifiedName~AuditEnumIndexerNotificationMatchesReflectionBinding"`
- **Result on `0041e256`:** Failed with `Assert.Equal() Failure: Collections differ at index 1 — Expected: "updated", Actual: "initial"`. Index 0, the reflection binding, is `"updated"`.

## Possible duplicates

None found. Searched `gh search issues --repo dotnet/maui` for: "enum indexer binding", "BindingSourceGen enum indexer PropertyChanged", "indexer PropertyChanged Item enum", "compiled binding enum indexer Item", "Binding.Create indexer".

_Prepared with AI assistance._
