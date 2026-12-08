using BenchmarkDotNet.Attributes;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;

namespace Microsoft.Maui.Benchmarks
{
	/// <summary>
	/// Repeated measure + arrange passes of a Controls FlexLayout whose children don't change between
	/// passes, covering children in their default order, children reordered with FlexLayout.Order and
	/// a measure with an unconstrained main axis.
	/// </summary>
	[MemoryDiagnoser]
	public class FlexLayoutPassBenchmarker
	{
		const double ItemSize = 20;
		const double Width = 400;

		Layout _layout;

		[Params(false, true)]
		public bool UseFlexLayout2 { get; set; }

		[Params(10, 100)]
		public int Items { get; set; }

		[Params(false, true)]
		public bool Reordered { get; set; }

		[GlobalSetup]
		public void Setup()
		{
			_layout = UseFlexLayout2 ? new FlexLayout2 { Wrap = FlexWrap.Wrap } : new FlexLayout { Wrap = FlexWrap.Wrap };
			_layout.Parent = new ContentView();

			for (int i = 0; i < Items; i++)
			{
				var view = new FixedSizeView(ItemSize, ItemSize);
				if (Reordered)
				{
					if (UseFlexLayout2)
						FlexLayout2.SetOrder(view, (Items - i) % 3);
					else
						FlexLayout.SetOrder(view, (Items - i) % 3);
				}

				_layout.Add(view);
			}
		}

		[Benchmark]
		public Size MeasureAndArrange()
		{
			var size = Measure(Width);
			_layout.CrossPlatformArrange(new Rect(0, 0, Width, size.Height));
			return size;
		}

		[Benchmark]
		public Size UnconstrainedMeasure() => Measure(double.PositiveInfinity);

		Size Measure(double width) => _layout is FlexLayout legacy
			? legacy.CrossPlatformMeasure(width, double.PositiveInfinity)
			: _layout.CrossPlatformMeasure(width, double.PositiveInfinity);

		class FixedSizeView : View
		{
			readonly Size _size;

			public FixedSizeView(double width, double height) => _size = new Size(width, height);

			protected override Size MeasureOverride(double widthConstraint, double heightConstraint) => _size;
		}
	}
}
