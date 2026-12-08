using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
using static Microsoft.Maui.Primitives.Dimension;

namespace Microsoft.Maui.Controls
{
	sealed class FlexLayout2Manager : LayoutManager
	{
		readonly FlexLayout2 _layout;
		readonly ConditionalWeakTable<IView, IntrinsicSize> _intrinsicSizes = new();
		int _measureVersion;

		public FlexLayout2Manager(FlexLayout2 layout) : base(layout) => _layout = layout;

		public override Size Measure(double widthConstraint, double heightConstraint)
		{
			widthConstraint = NormalizeConstraint(widthConstraint);
			heightConstraint = NormalizeConstraint(heightConstraint);
			var padding = _layout.Padding;
			IView view = _layout;
			var width = ResolveConstraints(widthConstraint, view.Width, widthConstraint, max: view.MaximumWidth);
			var height = ResolveConstraints(heightConstraint, view.Height, heightConstraint, max: view.MaximumHeight);
			var size = Run(Math.Max(0, width - padding.HorizontalThickness), Math.Max(0, height - padding.VerticalThickness),
				Point.Zero, measure: true);

			return new Size(
				ResolveConstraints(widthConstraint, view.Width, size.Width + padding.HorizontalThickness, view.MinimumWidth, view.MaximumWidth),
				ResolveConstraints(heightConstraint, view.Height, size.Height + padding.VerticalThickness, view.MinimumHeight, view.MaximumHeight));
		}

		public override Size ArrangeChildren(Rect bounds)
		{
			var padding = _layout.Padding;
			Run(Math.Max(0, bounds.Width - padding.HorizontalThickness), Math.Max(0, bounds.Height - padding.VerticalThickness),
				new Point(bounds.X + padding.Left, bounds.Y + padding.Top), measure: false);
			return bounds.Size;
		}

		Size Run(double width, double height, Point origin, bool measure)
		{
			var direction = _layout.Direction;
			var horizontal = direction is FlexDirection.Row or FlexDirection.RowReverse;
			var reverse = direction is FlexDirection.RowReverse or FlexDirection.ColumnReverse;
			var wrap = _layout.Wrap;
			var alignItems = _layout.AlignItems;
			var main = horizontal ? width : height;
			var cross = horizontal ? height : width;
			var itemGap = horizontal ? _layout.ColumnGap : _layout.RowGap;
			var lineGap = horizontal ? _layout.RowGap : _layout.ColumnGap;
			var count = _layout.Count;
			var version = measure ? ++_measureVersion : _measureVersion;
			if (count == 0)
				return Size.Zero;

			var items = ArrayPool<Item>.Shared.Rent(count);
			var lines = ArrayPool<Line>.Shared.Rent(wrap == FlexWrap.NoWrap ? 1 : count);
			int used = 0;
			try
			{
				bool sort = false;
				int flowCount = 0;
				for (int i = 0; i < count; i++)
				{
					var view = _layout[i];
					if (view.Visibility == Visibility.Collapsed)
						continue;

					var bindable = view as BindableObject;
					var absolute = view is FlexLayout2 { Position: FlexPosition.Absolute };
					var order = bindable is null ? 0 : FlexLayout2.GetOrder(bindable);
					sort |= order != 0 || absolute;
					if (!absolute)
						flowCount++;
					items[used++] = new Item
					{
						View = view,
						Absolute = absolute,
						Order = order,
						Basis = bindable is null ? FlexBasis.Auto : FlexLayout2.GetBasis(bindable),
						Grow = bindable is null ? 0 : FlexLayout2.GetGrow(bindable),
						Shrink = bindable is null ? 1 : FlexLayout2.GetShrink(bindable),
						Alignment = bindable is null ? FlexAlignSelf.Auto : FlexLayout2.GetAlignSelf(bindable)
					};
				}

				if (sort)
					SortItems(items, used);

				for (int i = 0; i < flowCount; i++)
				{
					ref var item = ref items[i];
					var view = item.View;
					var margins = view.Margin;
					var margin = horizontal ? margins.HorizontalThickness : margins.VerticalThickness;
					var requested = horizontal ? view.Width : view.Height;
					var measured = measure
						? MeasureChild(view, horizontal, double.PositiveInfinity, cross)
						: _intrinsicSizes.TryGetValue(view, out var previous) && previous.Horizontal == horizontal
							? previous.Size : view.DesiredSize;
					item.Intrinsic = measured;
					item.Cross = Cross(measure ? measured : view.DesiredSize, horizontal);
					item.ExplicitCross = IsExplicitSet(horizontal ? view.Height : view.Width);
					if (!measure && item.ExplicitCross)
						item.Cross = Math.Max(0, horizontal ? view.Height + margins.VerticalThickness : view.Width + margins.HorizontalThickness);

					var basis = item.Basis;
					var natural = IsExplicitSet(requested) ? requested + margin : Main(measured, horizontal);
					var length = basis.IsAuto || (basis.IsRelative && double.IsPositiveInfinity(main))
						? natural : (basis.IsRelative ? basis.Length * main : basis.Length) + margin;
					item.Minimum = Math.Max(0, ResolveMinimum(horizontal ? view.MinimumWidth : view.MinimumHeight) + margin);
					item.Maximum = Math.Max(item.Minimum, (horizontal ? view.MaximumWidth : view.MaximumHeight) + margin);
					item.Main = Math.Min(item.Maximum, Math.Max(item.Minimum, length));
				}

				int lineCount = 0;
				double desiredMain = 0;
				double desiredCross = 0;
				for (int start = 0; start < flowCount;)
				{
					int end = start + 1;
					double usedMain = items[start].Main;
					while (end < flowCount)
					{
						var next = usedMain + itemGap + items[end].Main;
						if (wrap != FlexWrap.NoWrap && next > main && next - main > 0.0001)
							break;
						usedMain = next;
						end++;
					}
					if (!double.IsPositiveInfinity(main))
						Distribute(items.AsSpan(start, end - start), main - usedMain);

					var lineMain = itemGap * (end - start - 1);
					double lineCross = 0;
					for (int i = start; i < end; i++)
					{
						ref var item = ref items[i];
						// Wrapping content must report its cross size at its allocated main size.
						if (measure && item.Main != Main(item.Intrinsic, horizontal))
							item.Cross = Cross(MeasureChild(item.View, horizontal, item.Main, cross), horizontal);
						lineMain += item.Main;
						lineCross = Math.Max(lineCross, item.Cross);
					}

					lines[lineCount++] = new Line(start, end, lineMain, lineCross);
					desiredMain = Math.Max(desiredMain, lineMain);
					desiredCross += lineCross;
					start = end;
				}
				desiredCross += lineGap * Math.Max(0, lineCount - 1);

				if (measure)
				{
					for (int i = flowCount; i < used; i++)
						items[i].View.Measure(width, height);

					if (version == _measureVersion)
					{
						for (int i = 0; i < flowCount; i++)
						{
							ref var item = ref items[i];
							var intrinsic = _intrinsicSizes.GetValue(item.View, static _ => new IntrinsicSize());
							intrinsic.Size = item.Intrinsic;
							intrinsic.Horizontal = horizontal;
						}
					}
				}
				else if (version == _measureVersion)
				{
					Arrange(items, lines.AsSpan(0, lineCount), origin, horizontal, reverse, wrap, alignItems,
						main, cross, desiredCross, itemGap, lineGap);
					for (int i = flowCount; i < used; i++)
					{
						var view = items[i].View;
						view.Arrange(new Rect(origin, view.DesiredSize));
					}
				}

				return horizontal ? new Size(desiredMain, desiredCross) : new Size(desiredCross, desiredMain);
			}
			finally
			{
				Array.Clear(items, 0, used);
				ArrayPool<Item>.Shared.Return(items);
				ArrayPool<Line>.Shared.Return(lines);
			}
		}

		void Arrange(Item[] items, ReadOnlySpan<Line> lines, Point origin, bool horizontal, bool reverse, FlexWrap wrap,
			FlexAlignItems alignItems, double main, double cross, double desiredCross, double itemGap, double lineGap)
		{
			var justify = (FlexAlignContent)_layout.JustifyContent;
			var contentAlignment = _layout.AlignContent;
			var crossFree = Math.Max(0, cross - desiredCross);
			var (crossOffset, crossSpacing) = Align(contentAlignment, crossFree, lines.Length);
			var stretch = contentAlignment == FlexAlignContent.Stretch && lines.Length > 0 ? crossFree / lines.Length : 0;
			if (wrap == FlexWrap.NoWrap)
				crossOffset = 0;

			foreach (var line in lines)
			{
				var lineCross = wrap == FlexWrap.NoWrap ? cross : line.Cross + stretch;
				var (mainOffset, mainSpacing) = Align(justify, Math.Max(0, main - line.Main), line.End - line.Start);
				for (int i = line.Start; i < line.End; i++)
				{
					ref var item = ref items[i];
					var alignment = item.Alignment == FlexAlignSelf.Auto ? (FlexAlignSelf)alignItems : item.Alignment;
					var itemCross = alignment == FlexAlignSelf.Stretch && !item.ExplicitCross ? lineCross : item.Cross;
					var extra = Math.Max(0, lineCross - itemCross);
					var offset = alignment switch
					{
						FlexAlignSelf.Center => extra / 2,
						FlexAlignSelf.End => extra,
						_ => 0
					};
					var m = reverse ? main - mainOffset - item.Main : mainOffset;
					var c = (wrap == FlexWrap.Reverse ? cross - crossOffset - lineCross : crossOffset) + offset;
					item.View.Arrange(horizontal
						? new Rect(origin.X + m, origin.Y + c, item.Main, itemCross)
						: new Rect(origin.X + c, origin.Y + m, itemCross, item.Main));
					mainOffset += item.Main + itemGap + mainSpacing;
				}
				crossOffset += lineCross + lineGap + crossSpacing;
			}
		}

		static void Distribute(Span<Item> items, double free)
		{
			bool grow = free > 0;
			double remaining = Math.Abs(free);
			while (remaining > 0.0001)
			{
				double factors = 0;
				foreach (ref var item in items)
				{
					if (Capacity(item, grow) > 0)
						factors += Factor(item, grow);
				}
				if (factors <= 0)
					return;

				bool clamped = false;
				var round = remaining;
				foreach (ref var item in items)
				{
					var capacity = Capacity(item, grow);
					if (capacity <= 0)
						continue;

					var share = round * (Factor(item, grow) / factors);
					var change = Math.Min(capacity, share);
					item.Main += grow ? change : -change;
					remaining -= change;
					clamped |= change < share;
				}
				if (!clamped)
					return;
			}
		}

		static double Capacity(in Item item, bool grow) => grow ? item.Maximum - item.Main : item.Main - item.Minimum;
		static double Factor(in Item item, bool grow) => grow ? item.Grow : item.Shrink * item.Main;

		static (double Offset, double Spacing) Align(FlexAlignContent alignment, double free, int count) => alignment switch
		{
			FlexAlignContent.End => (free, 0),
			FlexAlignContent.Center => (free / 2, 0),
			FlexAlignContent.SpaceBetween when count > 1 => (0, free / (count - 1)),
			FlexAlignContent.SpaceAround when count > 0 => (free / count / 2, free / count),
			FlexAlignContent.SpaceEvenly => (free / (count + 1), free / (count + 1)),
			_ => (0, 0)
		};

		static Size MeasureChild(IView view, bool horizontal, double main, double cross) =>
			horizontal ? view.Measure(main, cross) : view.Measure(cross, main);

		static double Main(Size size, bool horizontal) => horizontal ? size.Width : size.Height;
		static double Cross(Size size, bool horizontal) => horizontal ? size.Height : size.Width;
		static double NormalizeConstraint(double value) => double.IsNaN(value) ? double.PositiveInfinity : Math.Max(0, value);

		sealed class IntrinsicSize
		{
			public Size Size;
			public bool Horizontal;
		}

		struct Item
		{
			public IView View;
			public int Order;
			public FlexBasis Basis;
			public FlexAlignSelf Alignment;
			public float Grow, Shrink;
			public double Main, Cross, Minimum, Maximum;
			public bool Absolute, ExplicitCross;
			public Size Intrinsic;
		}

		readonly record struct Line(int Start, int End, double Main, double Cross);

		static void SortItems(Item[] items, int count)
		{
			var keys = ArrayPool<ulong>.Shared.Rent(count);
			try
			{
				// Sort compact keys rather than moving measurement records on every comparison.
				// The low 31 bits preserve insertion order; the high bit puts out-of-flow items last.
				for (int i = 0; i < count; i++)
					keys[i] = ((ulong)(uint)(items[i].Order ^ int.MinValue) << 31) | (uint)i |
						(items[i].Absolute ? 1UL << 63 : 0);
				keys.AsSpan(0, count).Sort();

				for (int i = 0; i < count; i++)
				{
					var source = (int)(keys[i] & int.MaxValue);
					if (source == i)
						continue;

					var saved = items[i];
					var destination = i;
					while (source != i)
					{
						items[destination] = items[source];
						keys[destination] = (uint)destination;
						destination = source;
						source = (int)(keys[destination] & int.MaxValue);
					}
					items[destination] = saved;
					keys[destination] = (uint)destination;
				}
			}
			finally
			{
				ArrayPool<ulong>.Shared.Return(keys);
			}
		}
	}
}
