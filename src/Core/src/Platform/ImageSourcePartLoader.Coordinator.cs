#if IOS || ANDROID || WINDOWS
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;

#if IOS || MACCATALYST
using PlatformImage = UIKit.UIImage;
using PlatformView = UIKit.UIView;
#elif ANDROID
using PlatformImage = Android.Graphics.Drawables.Drawable;
using PlatformView = Android.Views.View;
#elif WINDOWS
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using PlatformImage = Microsoft.UI.Xaml.Media.ImageSource;
using PlatformView = Microsoft.UI.Xaml.FrameworkElement;
#endif

namespace Microsoft.Maui.Platform
{
	public partial class ImageSourcePartLoader
	{
		CoordinatedRequest? _coordinatedRequest;
		IImageSourceServiceResult<PlatformImage>? _displayedResult;
#if IOS || MACCATALYST
		float _displayedScale;

		internal bool RequiresReload(PlatformView view) =>
			_displayedResult?.IsResolutionDependent == true
				? _displayedScale != view.GetDisplayDensity()
				: SourceManager.RequiresReload(view);
#endif

		void ResetCoordinatedLoad()
		{
			var request = _coordinatedRequest;
			_coordinatedRequest = null;
			var result = _displayedResult;
			_displayedResult = null;
			request?.Cancellation.Cancel();
			if (result is not null)
			{
				Setter.SetImageSource(null);
				result.Dispose();
			}
			request?.Image.UpdateIsLoading(false);
		}

		async Task UpdateCoordinatedSourceAsync(ICoordinatedImage image, IElementHandler handler, PlatformView view)
		{
			var previous = _coordinatedRequest;
			using var cancellation = new CancellationTokenSource();
			var source = image.Source;
			var request = new CoordinatedRequest(image, cancellation);
			_coordinatedRequest = request;
			previous?.Cancellation.Cancel();
			SourceManager.Reset();

			Task loadingPlaceholder = Task.CompletedTask;
			try
			{
#if ANDROID
				if (_hasDirectImageViewLoad && view is global::Android.Widget.ImageView imageView)
				{
					// Glide rejects clearing a view from inside one of its callbacks.
					await Task.Yield();
					if (!IsCurrent())
						return;

					_hasDirectImageViewLoad = false;
					PlatformInterop.CancelImageViewLoad(imageView);
				}
#endif
				if (source is null || source.IsEmpty)
				{
					SetCoordinatedImage(null);
					image.UpdateIsLoading(false);
					return;
				}

#if IOS || WINDOWS
				var scale = handler.MauiContext?.GetOptionalPlatformWindow()?.GetDisplayDensity() ?? 1.0f;
#else
				const float scale = 1.0f;
#endif
				var services = _imageSourceServiceProvider ??= handler.GetRequiredService<IImageSourceServiceProvider>();
				image.UpdateIsLoading(true);
				if (!IsCurrent())
					return;

				loadingPlaceholder = ShowPlaceholderAsync(image.LoadingPlaceholder, whileLoading: true);

				IImageSourceServiceResult<PlatformImage>? result;
				Exception? error = null;
				try
				{
					result = await LoadCoordinatedImageAsync(source, services, view, scale, cancellation.Token);
				}
				catch (OperationCanceledException)
				{
					request.IsLoading = false;
					if (IsCurrent())
					{
						SetCoordinatedImage(null);
						image.UpdateIsLoading(false);
					}
					return;
				}
				catch (Exception ex)
				{
					result = null;
					error = ex;
				}

				request.IsLoading = false;
				if (!IsCurrent())
				{
					result?.Dispose();
					return;
				}

				SetCoordinatedImage(result, scale);
				image.UpdateIsLoading(false);
				if (!IsCurrent())
					return;

				if (error is null)
				{
					image.ImageLoaded();
				}
				else
				{
					handler.MauiContext?.CreateLogger<ImageSourcePartLoader>()?.LogWarning(error, "Unable to load the requested image.");
					image.ImageLoadFailed(error);
					if (IsCurrent())
						await ShowPlaceholderAsync(image.ErrorPlaceholder, whileLoading: false);
				}

				async Task ShowPlaceholderAsync(IImageSource? placeholder, bool whileLoading)
				{
					if (placeholder is null || ReferenceEquals(placeholder, source) || placeholder.IsEmpty)
						return;

					IImageSourceServiceResult<PlatformImage> placeholderResult;
					try
					{
						placeholderResult = await LoadCoordinatedImageAsync(placeholder, services, view, scale, cancellation.Token);
					}
					catch (OperationCanceledException)
					{
						return;
					}
					catch (Exception ex)
					{
						if (IsCurrent() && request.IsLoading == whileLoading)
							handler.MauiContext?.CreateLogger<ImageSourcePartLoader>()?.LogWarning(ex, "Unable to load the image placeholder.");
						return;
					}

					if (IsCurrent() && request.IsLoading == whileLoading)
						SetCoordinatedImage(placeholderResult, scale);
					else
						placeholderResult.Dispose();
				}
			}
			finally
			{
				if (ReferenceEquals(_coordinatedRequest, request))
					_coordinatedRequest = null;

				cancellation.Cancel();
				await loadingPlaceholder;
			}

			bool IsCurrent() =>
				ReferenceEquals(_coordinatedRequest, request) &&
				ReferenceEquals(Setter.ImageSourcePart, image) &&
				ReferenceEquals(handler.PlatformView, view) &&
				ReferenceEquals(image.Source, source);
		}

		void SetCoordinatedImage(IImageSourceServiceResult<PlatformImage>? result, float scale = 1.0f)
		{
			var previous = _displayedResult;
			_displayedResult = result;
#if IOS || MACCATALYST
			_displayedScale = scale;
#endif
			try
			{
				Setter.SetImageSource(result?.Value);
#if ANDROID
				Setter.Handler?.UpdateValue(nameof(IImage.IsAnimationPlaying));
#endif
			}
			finally
			{
				previous?.Dispose();
			}
		}

		static async Task<IImageSourceServiceResult<PlatformImage>> LoadCoordinatedImageAsync(
			IImageSource source, IImageSourceServiceProvider services, PlatformView view, float scale, CancellationToken token)
		{
			var service = services.GetRequiredImageSourceService(source);
#if ANDROID
			var result = await service.GetDrawableAsync(source, view.Context!, token);
#elif IOS
			var result = await service.GetImageAsync(source, scale, token);
#elif WINDOWS
			var result = await service.GetImageSourceAsync(source, scale, token);
#endif
			try
			{
				token.ThrowIfCancellationRequested();
				if (result?.Value is null)
					throw new InvalidOperationException("The image source did not provide an image.");

#if WINDOWS
				// Packaged file images otherwise decode after assignment, which would replace the loading placeholder too early.
				if (result.Value is BitmapImage { PixelWidth: 0, UriSource: { Scheme: "ms-appx" } uri })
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

				if (result.Value is BitmapSource { PixelWidth: <= 0 } or BitmapSource { PixelHeight: <= 0 })
					throw new InvalidOperationException("The image source did not provide a decoded bitmap.");
#endif
				return result;
			}
			catch
			{
				result?.Dispose();
				throw;
			}
		}

		sealed class CoordinatedRequest(ICoordinatedImage image, CancellationTokenSource cancellation)
		{
			public ICoordinatedImage Image { get; } = image;
			public CancellationTokenSource Cancellation { get; } = cancellation;
			public bool IsLoading { get; set; } = true;
		}
	}
}
#endif
