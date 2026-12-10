using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Maui.Controls.Sample.Issues;

[Issue(IssueTracker.Github, 41589, "GraphicsView should not mirror custom drawing in RTL", PlatformAffected.Android | PlatformAffected.iOS)]
public class Issue41589 : ContentPage
{
	static readonly RectF Marker = new(20, 30, 40, 40);

	public Issue41589()
	{
		var drawable = new TextAndMarkerDrawable();
		var leftToRight = CreateGraphicsView("GraphicsLtr", FlowDirection.LeftToRight, drawable);
		var rightToLeft = CreateGraphicsView("GraphicsRtl", FlowDirection.RightToLeft, drawable);
		var result = new Label { AutomationId = "MarkerResult", Text = "Waiting" };

		rightToLeft.StartInteraction += (_, args) =>
		{
			result.Text = args.Touches.Length == 1 && Marker.Contains(args.Touches[0])
				? "Marker tapped"
				: "Outside marker";
		};

		Content = new VerticalStackLayout { Children = { leftToRight, rightToLeft, result } };
	}

	static GraphicsView CreateGraphicsView(string id, FlowDirection direction, IDrawable drawable) => new()
	{
		AutomationId = id,
		FlowDirection = direction,
		Drawable = drawable,
		BackgroundColor = Colors.White,
		HorizontalOptions = LayoutOptions.Center,
		WidthRequest = 160,
		HeightRequest = 100
	};

	class TextAndMarkerDrawable : IDrawable
	{
		public void Draw(ICanvas canvas, RectF dirtyRect)
		{
			canvas.FillColor = Colors.Red;
			canvas.FillRectangle(Marker);
			canvas.FontColor = Colors.Black;
			canvas.FontSize = 20;
			canvas.DrawString("ABC 123", 70, 0, 90, 100, HorizontalAlignment.Left, VerticalAlignment.Center);
		}
	}
}
