using System;
using Microsoft.Maui.Layouts;

namespace Microsoft.Maui.Controls
{
	/// <summary>Arranges children in flexible rows or columns, with optional wrapping and fixed gaps.</summary>
	[ContentProperty(nameof(Children))]
	public class FlexLayout2 : Layout
	{
		/// <summary>Bindable property for <see cref="Direction"/>.</summary>
		public static readonly BindableProperty DirectionProperty = CreateLayoutProperty(nameof(Direction), FlexDirection.Row);
		/// <summary>Bindable property for <see cref="Wrap"/>.</summary>
		public static readonly BindableProperty WrapProperty = CreateLayoutProperty(nameof(Wrap), FlexWrap.NoWrap);
		/// <summary>Bindable property for <see cref="JustifyContent"/>.</summary>
		public static readonly BindableProperty JustifyContentProperty = CreateLayoutProperty(nameof(JustifyContent), FlexJustify.Start);
		/// <summary>Bindable property for <see cref="AlignContent"/>.</summary>
		public static readonly BindableProperty AlignContentProperty = CreateLayoutProperty(nameof(AlignContent), FlexAlignContent.Stretch);
		/// <summary>Bindable property for <see cref="AlignItems"/>.</summary>
		public static readonly BindableProperty AlignItemsProperty = CreateLayoutProperty(nameof(AlignItems), FlexAlignItems.Stretch);
		/// <summary>Bindable property for <see cref="Position"/>.</summary>
		public static readonly BindableProperty PositionProperty = CreateLayoutProperty(nameof(Position), FlexPosition.Relative);
		/// <summary>Bindable property for <see cref="RowGap"/>.</summary>
		public static readonly BindableProperty RowGapProperty = CreateLayoutProperty(nameof(RowGap), 0d, (_, value) => IsGap((double)value));
		/// <summary>Bindable property for <see cref="ColumnGap"/>.</summary>
		public static readonly BindableProperty ColumnGapProperty = CreateLayoutProperty(nameof(ColumnGap), 0d, (_, value) => IsGap((double)value));

		/// <summary>Bindable property for the attached order value.</summary>
		public static readonly BindableProperty OrderProperty = CreateChildProperty("Order", 0);
		/// <summary>Bindable property for the attached grow factor.</summary>
		public static readonly BindableProperty GrowProperty = CreateChildProperty("Grow", 0f, (_, value) => IsFactor((float)value));
		/// <summary>Bindable property for the attached shrink factor.</summary>
		public static readonly BindableProperty ShrinkProperty = CreateChildProperty("Shrink", 1f, (_, value) => IsFactor((float)value));
		/// <summary>Bindable property for the attached alignment override.</summary>
		public static readonly BindableProperty AlignSelfProperty = CreateChildProperty("AlignSelf", FlexAlignSelf.Auto);
		/// <summary>Bindable property for the attached initial main-axis size.</summary>
		public static readonly BindableProperty BasisProperty = CreateChildProperty("Basis", FlexBasis.Auto,
			(_, value) => ((FlexBasis)value).IsAuto || IsFactor(((FlexBasis)value).Length));

		/// <summary>Gets or sets the main axis and its direction.</summary>
		public FlexDirection Direction { get => (FlexDirection)GetValue(DirectionProperty); set => SetValue(DirectionProperty, value); }
		/// <summary>Gets or sets how children wrap into additional lines.</summary>
		public FlexWrap Wrap { get => (FlexWrap)GetValue(WrapProperty); set => SetValue(WrapProperty, value); }
		/// <summary>Gets or sets how remaining main-axis space is distributed within a line.</summary>
		public FlexJustify JustifyContent { get => (FlexJustify)GetValue(JustifyContentProperty); set => SetValue(JustifyContentProperty, value); }
		/// <summary>Gets or sets how lines are distributed along the cross axis when wrapping is enabled.</summary>
		public FlexAlignContent AlignContent { get => (FlexAlignContent)GetValue(AlignContentProperty); set => SetValue(AlignContentProperty, value); }
		/// <summary>Gets or sets the default cross-axis alignment of each child.</summary>
		public FlexAlignItems AlignItems { get => (FlexAlignItems)GetValue(AlignItemsProperty); set => SetValue(AlignItemsProperty, value); }
		/// <summary>Gets or sets whether this layout participates in the flex flow of a parent <see cref="FlexLayout2"/>.</summary>
		public FlexPosition Position { get => (FlexPosition)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
		/// <summary>Gets or sets the fixed vertical gap between adjacent items or lines.</summary>
		public double RowGap { get => (double)GetValue(RowGapProperty); set => SetValue(RowGapProperty, value); }
		/// <summary>Gets or sets the fixed horizontal gap between adjacent items or lines.</summary>
		public double ColumnGap { get => (double)GetValue(ColumnGapProperty); set => SetValue(ColumnGapProperty, value); }

		/// <summary>Gets the order for <paramref name="bindable"/>.</summary>
		public static int GetOrder(BindableObject bindable) => (int)bindable.GetValue(OrderProperty);
		/// <summary>Sets the order for <paramref name="bindable"/>.</summary>
		public static void SetOrder(BindableObject bindable, int value) => bindable.SetValue(OrderProperty, value);
		/// <summary>Gets the grow factor for <paramref name="bindable"/>.</summary>
		public static float GetGrow(BindableObject bindable) => (float)bindable.GetValue(GrowProperty);
		/// <summary>Sets the grow factor for <paramref name="bindable"/>.</summary>
		public static void SetGrow(BindableObject bindable, float value) => bindable.SetValue(GrowProperty, value);
		/// <summary>Gets the shrink factor for <paramref name="bindable"/>.</summary>
		public static float GetShrink(BindableObject bindable) => (float)bindable.GetValue(ShrinkProperty);
		/// <summary>Sets the shrink factor for <paramref name="bindable"/>.</summary>
		public static void SetShrink(BindableObject bindable, float value) => bindable.SetValue(ShrinkProperty, value);
		/// <summary>Gets the cross-axis alignment override for <paramref name="bindable"/>.</summary>
		public static FlexAlignSelf GetAlignSelf(BindableObject bindable) => (FlexAlignSelf)bindable.GetValue(AlignSelfProperty);
		/// <summary>Sets the cross-axis alignment override for <paramref name="bindable"/>.</summary>
		public static void SetAlignSelf(BindableObject bindable, FlexAlignSelf value) => bindable.SetValue(AlignSelfProperty, value);
		/// <summary>Gets the initial main-axis size for <paramref name="bindable"/>.</summary>
		public static FlexBasis GetBasis(BindableObject bindable) => (FlexBasis)bindable.GetValue(BasisProperty);
		/// <summary>Sets the initial main-axis size for <paramref name="bindable"/>.</summary>
		public static void SetBasis(BindableObject bindable, FlexBasis value) => bindable.SetValue(BasisProperty, value);

		/// <inheritdoc />
		protected override ILayoutManager CreateLayoutManager() => new FlexLayout2Manager(this);

		static BindableProperty CreateLayoutProperty<T>(string name, T value, BindableProperty.ValidateValueDelegate? validate = null)
			where T : struct => BindableProperty.Create(name, typeof(T), typeof(FlexLayout2), value, validateValue: validate,
				propertyChanged: static (bindable, _, _) =>
				{
					var layout = (FlexLayout2)bindable;
					layout.InvalidateMeasure();
					if (layout.Parent is FlexLayout2 parent)
						parent.InvalidateMeasure();
				});

		static BindableProperty CreateChildProperty<T>(string name, T value, BindableProperty.ValidateValueDelegate? validate = null)
			where T : struct => BindableProperty.CreateAttached(name, typeof(T), typeof(FlexLayout2), value, validateValue: validate,
				propertyChanged: static (bindable, _, _) =>
				{
					if (bindable is Element { Parent: FlexLayout2 parent })
						parent.InvalidateMeasure();
				});

		static bool IsGap(double value) => value >= 0 && !double.IsInfinity(value);
		static bool IsFactor(float value) => value >= 0 && !float.IsInfinity(value);
	}
}
