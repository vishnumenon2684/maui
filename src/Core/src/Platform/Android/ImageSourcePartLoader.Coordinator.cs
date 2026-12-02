using System;
using System.Threading;
using System.Threading.Tasks;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;

namespace Microsoft.Maui.Platform
{
	public partial class ImageSourcePartLoader
	{
		partial void PrepareCoordinatedLoad(View view, Func<bool> isCurrent, ref Task? preparation)
		{
			if (_hasDirectImageViewLoad && view is ImageView imageView)
				preparation = ClearDirectLoadAsync(imageView, isCurrent);
		}

		async Task ClearDirectLoadAsync(ImageView imageView, Func<bool> isCurrent)
		{
			// Glide rejects clearing a view from inside one of its callbacks.
			await Task.Yield();
			if (!isCurrent())
				return;

			_hasDirectImageViewLoad = false;
			PlatformInterop.CancelImageViewLoad(imageView);
		}

		static float GetCoordinatedImageScale(IElementHandler handler) => 1.0f;

		static Task<IImageSourceServiceResult<Drawable>?> LoadPlatformImageAsync(
			IImageSourceService service, IImageSource source, View view, float scale, CancellationToken token) =>
			service.GetDrawableAsync(source, view.Context!, token);

		partial void OnCoordinatedImageApplied() =>
			Setter.Handler?.UpdateValue(nameof(IImage.IsAnimationPlaying));
	}
}
