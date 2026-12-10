using ImageMagick;
using NUnit.Framework;
using UITest.Appium;
using UITest.Core;

namespace Microsoft.Maui.TestCases.Tests.Issues;

public class Issue41589 : _IssuesUITest
{
	public Issue41589(TestDevice device) : base(device) { }

	public override string Issue => "GraphicsView should not mirror custom drawing in RTL";

	[Test]
	[Category(UITestCategories.GraphicsView)]
	public void RightToLeftPreservesDrawingAndTouchCoordinates()
	{
		if (Device is not (TestDevice.Android or TestDevice.iOS))
			Assert.Ignore("This regression test applies to Android and iOS.");

		var ltr = App.WaitForElement("GraphicsLtr").GetRect();
		var rtl = App.WaitForElement("GraphicsRtl").GetRect();
		using var screenshot = new MagickImage(App.Screenshot());
		double scale = Device == TestDevice.iOS
			? (double)screenshot.Width / App.FindElement(AppiumQuery.ByXPath("//XCUIElementTypeWindow")).GetRect().Width
			: 1;

		using var expected = screenshot.Clone();
		using var actual = screenshot.Clone();
		var width = (uint)Math.Round(ltr.Width * scale);
		var height = (uint)Math.Round(ltr.Height * scale);
		expected.Crop(new MagickGeometry((int)Math.Round(ltr.X * scale), (int)Math.Round(ltr.Y * scale), width, height));
		actual.Crop(new MagickGeometry((int)Math.Round(rtl.X * scale), (int)Math.Round(rtl.Y * scale), width, height));
		expected.ResetPage();
		actual.ResetPage();

		using var pixels = expected.GetPixels();
		Assert.That(pixels.GetPixel((int)width / 4, (int)height / 2).ToColor(), Is.EqualTo(MagickColors.Red),
			"The LTR reference must contain the marker so two blank canvases cannot pass.");
		Assert.That(expected.Compare(actual, ErrorMetric.RootMeanSquared), Is.Zero,
			"RTL should render the same text and marker as LTR.");

		App.TapCoordinates(rtl.X + rtl.Width / 4, rtl.Y + rtl.Height / 2);
		Assert.That(App.WaitForTextToBePresentInElement("MarkerResult", "Marker tapped"), Is.True,
			"A tap on the drawn marker should report coordinates inside it.");
	}
}
