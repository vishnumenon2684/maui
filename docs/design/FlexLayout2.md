# FlexLayout2

`FlexLayout2` is an opt-in layout with an independent measure and arrange implementation. It does not change the existing `FlexLayout`.

```xml
<FlexLayout2 Direction="Row" Wrap="Wrap" ColumnGap="3" RowGap="4">
    <Label Text="One" />
    <Label Text="Two" />
    <Label Text="Three" />
</FlexLayout2>
```

The direction, wrapping, alignment, and justification properties use the existing MAUI flex enums and defaults. When switching controls, replace any `FlexLayout.Order`, `FlexLayout.Basis`, `FlexLayout.Grow`, `FlexLayout.Shrink`, or `FlexLayout.AlignSelf` assignments with the corresponding `FlexLayout2` attached properties. They are not shared with `FlexLayout`.

`RowGap` and `ColumnGap` specify fixed vertical and horizontal distances in device-independent units. They default to zero and must be finite and non-negative. Gaps apply between neighboring items or lines, not at the edges; collapsed children do not contribute gaps. Any extra space distributed by justification or alignment is in addition to these gaps.

An unconstrained axis allows children to contribute their natural size; a zero constraint represents no available space. A percentage basis uses the natural size on an unconstrained axis. During measurement, children whose main-axis allocation changes are measured with that allocation so their cross size can account for wrapping. Arrange computes placement without remeasuring children.
