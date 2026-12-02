using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using PlatformImage = Microsoft.UI.Xaml.Media.ImageSource;

namespace Microsoft.Maui.Platform
{
	public partial class ImageSourcePartLoader
	{
		static float GetCoordinatedImageScale(IElementHandler handler) =>
			handler.MauiContext?.GetOptionalPlatformWindow()?.GetDisplayDensity() ?? 1.0f;

		static async Task<IImageSourceServiceResult<PlatformImage>?> LoadPlatformImageAsync(
			IImageSourceService service, IImageSource source, FrameworkElement view, float scale, CancellationToken token)
		{
			var result = await service.GetImageSourceAsync(source, scale, token);
			try
			{
				token.ThrowIfCancellationRequested();
				// Decode packaged images before assignment so the loading placeholder stays visible until the image is ready.
				if (result?.Value is BitmapImage { PixelWidth: 0, UriSource: { Scheme: "ms-appx" } uri })
				{
					var file = await StorageFile.GetFileFromApplicationUriAsync(uri);
					using var stream = await file.OpenReadAsync();
					var bitmap = new BitmapImage();
					await bitmap.SetSourceAsync(stream);
					token.ThrowIfCancellationRequested();
					var isResolutionDependent = result.IsResolutionDependent;
					result.Dispose();
					result = new ImageSourceServiceResult(bitmap, isResolutionDependent);
				}

				if (result?.Value is BitmapSource { PixelWidth: <= 0 } or BitmapSource { PixelHeight: <= 0 })
					throw new InvalidOperationException("The image source did not provide a decoded bitmap.");

				return result;
			}
			catch
			{
				result?.Dispose();
				throw;
			}
		}
	}
}
