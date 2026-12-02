using System;

namespace Microsoft.Maui
{
	internal interface ICoordinatedImage : IImage
	{
		bool NeedsLoadCoordinator { get; }
		IImageSource? LoadingPlaceholder { get; }
		IImageSource? ErrorPlaceholder { get; }
		void ImageLoaded();
		void ImageLoadFailed(Exception exception);
	}
}
