using System.Threading;
using System.Threading.Tasks;
using UIKit;

namespace Microsoft.Maui.Platform
{
	public partial class ImageSourcePartLoader
	{
		static float GetCoordinatedImageScale(IElementHandler handler) =>
			handler.MauiContext?.GetOptionalPlatformWindow()?.GetDisplayDensity() ?? 1.0f;

		static Task<IImageSourceServiceResult<UIImage>?> LoadPlatformImageAsync(
			IImageSourceService service, IImageSource source, UIView view, float scale, CancellationToken token) =>
			service.GetImageAsync(source, scale, token);

		internal bool RequiresReload(UIView view) =>
			_displayedImage.Result?.IsResolutionDependent == true
				? _displayedImage.Scale != view.GetDisplayDensity()
				: SourceManager.RequiresReload(view);
	}
}
