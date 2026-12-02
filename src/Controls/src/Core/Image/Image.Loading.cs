#nullable enable
using System;
using System.ComponentModel;

namespace Microsoft.Maui.Controls
{
	public partial class Image : ICoordinatedImage
	{
		/// <summary>Bindable property for <see cref="LoadingPlaceholder"/>.</summary>
		public static readonly BindableProperty LoadingPlaceholderProperty = BindableProperty.Create(
			nameof(LoadingPlaceholder), typeof(ImageSource), typeof(Image), propertyChanged: OnPlaceholderChanged);

		/// <summary>Bindable property for <see cref="ErrorPlaceholder"/>.</summary>
		public static readonly BindableProperty ErrorPlaceholderProperty = BindableProperty.Create(
			nameof(ErrorPlaceholder), typeof(ImageSource), typeof(Image), propertyChanged: OnPlaceholderChanged);

		/// <summary>Gets or sets the optional image to display while <see cref="Source"/> is loading.</summary>
		[TypeConverter(typeof(ImageSourceConverter))]
		public ImageSource? LoadingPlaceholder
		{
			get => (ImageSource?)GetValue(LoadingPlaceholderProperty);
			set => SetValue(LoadingPlaceholderProperty, value);
		}

		/// <summary>Gets or sets the optional image to display if <see cref="Source"/> fails to load.</summary>
		[TypeConverter(typeof(ImageSourceConverter))]
		public ImageSource? ErrorPlaceholder
		{
			get => (ImageSource?)GetValue(ErrorPlaceholderProperty);
			set => SetValue(ErrorPlaceholderProperty, value);
		}

		/// <summary>Occurs on the UI thread after the requested image is loaded and applied to the control.</summary>
		/// <remarks>Subscribe before setting <see cref="Source"/>. This event does not wait for the control to be painted and does not report placeholder loads.</remarks>
		public event EventHandler? ImageLoaded;

		/// <summary>Occurs on the UI thread if the requested image fails to load.</summary>
		/// <remarks>Subscribe before setting <see cref="Source"/>. This event does not report canceled requests or placeholder failures.</remarks>
		public event EventHandler<ImageLoadFailedEventArgs>? ImageLoadFailed;

		static void OnPlaceholderChanged(BindableObject bindable, object? oldValue, object? newValue) =>
			((Image)bindable).Handler?.UpdateValue(nameof(Source));

		bool ICoordinatedImage.NeedsLoadCoordinator =>
			ImageLoaded is not null || ImageLoadFailed is not null || LoadingPlaceholder is not null || ErrorPlaceholder is not null;

		IImageSource? ICoordinatedImage.LoadingPlaceholder => LoadingPlaceholder;

		IImageSource? ICoordinatedImage.ErrorPlaceholder => ErrorPlaceholder;

		void ICoordinatedImage.ImageLoaded() => ImageLoaded?.Invoke(this, EventArgs.Empty);

		void ICoordinatedImage.ImageLoadFailed(Exception exception) =>
			ImageLoadFailed?.Invoke(this, new ImageLoadFailedEventArgs(exception));
	}
}
