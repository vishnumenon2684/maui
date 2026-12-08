using System;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
using Xunit;

namespace Microsoft.Maui.Controls.Core.UnitTests.Layouts
{
	[Category("Layout")]
	public class FlexLayout2Tests
	{
		[Fact]
		public void FixedGapContributesToDesiredSizeWithoutOuterGaps()
		{
			var first = new TestChild(6, 6);
			var second = new TestChild(6, 6);
			var third = new TestChild(6, 6);
			var layout = new FlexLayout2 { ColumnGap = 3, Children = { first, second, third } };

			var size = layout.CrossPlatformMeasure(double.PositiveInfinity, double.PositiveInfinity);
			layout.CrossPlatformArrange(new Rect(Point.Zero, size));

			Assert.Equal(new Size(24, 6), size);
			Assert.Equal(new Rect(0, 0, 6, 6), first.LastBounds);
			Assert.Equal(new Rect(9, 0, 6, 6), second.LastBounds);
			Assert.Equal(new Rect(18, 0, 6, 6), third.LastBounds);
		}

		[Fact]
		public void WrapUsesBothGapsAndIgnoresCollapsedChildren()
		{
			var first = new TestChild(6, 6);
			var second = new TestChild(6, 6);
			var layout = new FlexLayout2
			{
				Wrap = FlexWrap.Reverse,
				AlignContent = FlexAlignContent.Center,
				ColumnGap = 3,
				RowGap = 4,
				Children = { first, new TestChild(6, 6) { IsVisible = false }, second }
			};

			var size = layout.CrossPlatformMeasure(14, 30);
			layout.CrossPlatformArrange(new Rect(0, 0, 14, 30));

			Assert.Equal(new Size(6, 16), size);
			Assert.Equal(new Rect(0, 17, 6, 6), first.LastBounds);
			Assert.Equal(new Rect(0, 7, 6, 6), second.LastBounds);
		}

		[Fact]
		public void PercentageBasisDistinguishesZeroFromUnboundedHeight()
		{
			var child = new TestChild(20, 12);
			var layout = new FlexLayout2 { Direction = FlexDirection.Column, Children = { child } };
			FlexLayout2.SetBasis(child, new FlexBasis(0, isRelative: true));
			FlexLayout2.SetGrow(child, 1);

			Assert.Equal(new Size(20, 0), layout.CrossPlatformMeasure(100, 0));
			var natural = layout.CrossPlatformMeasure(100, double.PositiveInfinity);
			layout.CrossPlatformArrange(new Rect(Point.Zero, natural));

			Assert.Equal(new Size(20, 12), natural);
			Assert.Equal(new Rect(0, 0, 20, 12), child.LastBounds);
		}

		[Fact]
		public void ShrunkChildrenAreMeasuredAtTheirAllocatedWidthBeforeArrange()
		{
			var first = new TestChild(100, 10, wraps: true);
			var second = new TestChild(100, 10, wraps: true);
			var layout = new FlexLayout2 { AlignItems = FlexAlignItems.Center, Children = { first, second } };

			var size = layout.CrossPlatformMeasure(100, double.PositiveInfinity);
			Assert.Equal(new Size(100, 20), size);
			Assert.Equal(50, first.LastWidthConstraint);
			Assert.Equal(50, second.LastWidthConstraint);
			var measures = first.MeasureCount + second.MeasureCount;

			layout.CrossPlatformArrange(new Rect(Point.Zero, size));

			Assert.Equal(new Rect(0, 0, 50, 20), first.LastBounds);
			Assert.Equal(new Rect(50, 0, 50, 20), second.LastBounds);
			Assert.Equal(measures, first.MeasureCount + second.MeasureCount);
		}

		[Fact]
		public void GrowRedistributesSpaceWhenAnItemReachesItsMaximum()
		{
			var first = new TestChild(10, 10) { MaximumWidthRequest = 20 };
			var second = new TestChild(10, 20);
			var layout = new FlexLayout2 { AlignItems = FlexAlignItems.Center, ColumnGap = 3, Children = { first, second } };
			FlexLayout2.SetGrow(first, 1);
			FlexLayout2.SetGrow(second, 1);

			var size = layout.CrossPlatformMeasure(73, double.PositiveInfinity);
			layout.CrossPlatformArrange(new Rect(Point.Zero, size));

			Assert.Equal(new Size(73, 20), size);
			Assert.Equal(new Rect(0, 5, 20, 10), first.LastBounds);
			Assert.Equal(new Rect(23, 0, 50, 20), second.LastBounds);
		}

		[Fact]
		public void ChangingOrderUsesInsertionOrderForTies()
		{
			var first = new TestChild(10, 10);
			var second = new TestChild(10, 10);
			var third = new TestChild(10, 10);
			var layout = new FlexLayout2 { Children = { first, second, third } };
			var size = layout.CrossPlatformMeasure(30, 10);

			FlexLayout2.SetOrder(third, int.MinValue);
			layout.CrossPlatformArrange(new Rect(Point.Zero, size));

			Assert.Equal(0, third.LastBounds.X);
			Assert.Equal(10, first.LastBounds.X);
			Assert.Equal(20, second.LastBounds.X);
		}

		sealed class TestChild(double width, double height, bool wraps = false) : View
		{
			public Rect LastBounds { get; private set; }
			public double LastWidthConstraint { get; private set; }
			public int MeasureCount { get; private set; }

			protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
			{
				LastWidthConstraint = widthConstraint;
				MeasureCount++;
				return new Size(Math.Min(width, widthConstraint),
					Math.Min(heightConstraint, wraps && widthConstraint < width ? height * 2 : height));
			}

			protected override Size ArrangeOverride(Rect bounds)
			{
				LastBounds = bounds;
				return bounds.Size;
			}
		}
	}
}
