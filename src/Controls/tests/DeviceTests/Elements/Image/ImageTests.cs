using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform;
using Xunit;

namespace Microsoft.Maui.DeviceTests
{
	[Category(TestCategory.Image)]
	public partial class ImageTests : ControlsHandlerTestBase
	{
		void SetupBuilder(IPropertyMapper mapper = null, Action<MauiAppBuilder> configure = null)
		{
			EnsureHandlerCreated(builder =>
			{
				builder.ConfigureMauiHandlers(handlers =>
				{
					if (mapper is null)
						handlers.AddHandler<Image, ImageHandler>();
					else
						handlers.AddHandler<Image>(_ => new ImageHandler(mapper));
				});
				configure?.Invoke(builder);
			});
		}

		Dictionary<IImage, Task> TrackSourceRequests(Action<MauiAppBuilder> configure = null)
		{
			var requests = new Dictionary<IImage, Task>();
			SetupBuilder(new PropertyMapper<IImage, IImageHandler>(ImageHandler.Mapper)
			{
				[nameof(IImage.Source)] = (handler, view) => requests[view] = ImageHandler.MapSourceAsync(handler, view),
			}, configure);
			return requests;
		}

		[Fact]
		public async Task ReplacedImageRequestDoesNotReportFailureOrReplaceNewImage()
		{
			Task request = Task.CompletedTask;
			SetupBuilder(new PropertyMapper<IImage, IImageHandler>(ImageHandler.Mapper)
			{
				[nameof(IImage.Source)] = (handler, view) => request = ImageHandler.MapSourceAsync(handler, view),
			});
			var image = new Image { LoadingPlaceholder = "red.png", WidthRequest = 40, HeightRequest = 40 };
			var oldLoadStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			var oldLoad = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
			var loaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			var timeout = TimeSpan.FromSeconds(15);
			var loadedCount = 0;
			var failedCount = 0;
			image.ImageLoaded += (_, _) =>
			{
				loadedCount++;
				loaded.TrySetResult(!image.Dispatcher.IsDispatchRequired);
			};
			image.ImageLoadFailed += (_, _) => failedCount++;

			await CreateHandlerAndAddToWindow<ImageHandler>(image, async handler =>
			{
				var oldSource = ImageSource.FromStream(_ =>
				{
					oldLoadStarted.TrySetResult();
					return oldLoad.Task;
				});
				var newSource = ImageSource.FromFile("green.png");
				try
				{
					image.Source = oldSource;
					var oldRequest = request;
					await oldLoadStarted.Task.WaitAsync(timeout);
					await AssertHelpers.AssertEventually(() => HasPlatformImage(handler), timeout: 5000);
					await handler.PlatformView.AssertContainsColor(Colors.Red, handler.MauiContext);
					Assert.Same(oldSource, image.Source);
					Assert.True(image.IsLoading);

					image.Source = newSource;
					Assert.True(await loaded.Task.WaitAsync(timeout));
					oldLoad.SetException(new IOException("The superseded request failed."));
					await oldRequest.WaitAsync(timeout);
					await request.WaitAsync(timeout);

					await handler.PlatformView.AssertContainsColor(Colors.Lime, handler.MauiContext);
					Assert.Same(newSource, image.Source);
					Assert.False(image.IsLoading);
					Assert.Equal(1, loadedCount);
					Assert.Equal(0, failedCount);
				}
				finally
				{
					oldLoad.TrySetCanceled();
				}
			});
		}

		[Fact]
		public async Task FailedImageDisplaysErrorPlaceholderWithoutChangingSource()
		{
			SetupBuilder();
			var image = new Image { ErrorPlaceholder = "red.png", WidthRequest = 40, HeightRequest = 40 };
			var loadedCount = 0;
			var failed = new TaskCompletionSource<ImageLoadFailedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
			image.ImageLoaded += (_, _) => loadedCount++;
			image.ImageLoadFailed += (_, args) => failed.SetResult(args);

			await CreateHandlerAndAddToWindow<ImageHandler>(image, async handler =>
			{
				var source = ImageSource.FromStream(_ => Task.FromException<Stream>(new IOException("Image unavailable.")));
				image.Source = source;

				var args = await failed.Task.WaitAsync(TimeSpan.FromSeconds(15));
				Assert.NotNull(args.Exception);
				await AssertHelpers.AssertEventually(() => HasPlatformImage(handler), timeout: 5000);
				await handler.PlatformView.AssertContainsColor(Colors.Red, handler.MauiContext);
				Assert.Same(source, image.Source);
				Assert.False(image.IsLoading);
				Assert.Equal(0, loadedCount);
			});
		}

		[Fact]
		public async Task DisconnectedImageRequestDoesNotRaiseEventsOrAffectAnotherImage()
		{
			var requests = TrackSourceRequests();
			var first = new Image { WidthRequest = 40, HeightRequest = 40 };
			var second = new Image { WidthRequest = 40, HeightRequest = 40 };
			var layout = new VerticalStackLayout { first };
			var timeout = TimeSpan.FromSeconds(15);
			var firstLoadStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			var firstLoad = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
			var firstLoadedCount = 0;
			var firstFailedCount = 0;
			var secondLoadedCount = 0;
			var secondFailedCount = 0;
			first.ImageLoaded += (_, _) => firstLoadedCount++;
			first.ImageLoadFailed += (_, _) => firstFailedCount++;
			second.ImageLoaded += (_, _) => secondLoadedCount++;
			second.ImageLoadFailed += (_, _) => secondFailedCount++;

			await CreateHandlerAndAddToWindow(layout, async () =>
			{
				try
				{
					first.Source = ImageSource.FromStream(_ =>
					{
						firstLoadStarted.TrySetResult();
						return firstLoad.Task;
					});
					var firstRequest = requests[first];
					await firstLoadStarted.Task.WaitAsync(timeout);
					Assert.True(first.IsLoading);

					var firstHandler = Assert.IsType<ImageHandler>(first.Handler);
					Assert.True(layout.Remove(first));
					// Removing a child from the layout need not disconnect its handler.
					((IElementHandler)firstHandler).DisconnectHandler();
					Assert.Null(first.Handler);

					layout.Add(second);
					await OnLoadedAsync(second);
					var secondHandler = Assert.IsType<ImageHandler>(second.Handler);
					var secondSource = ImageSource.FromFile("green.png");
					second.Source = secondSource;
					await requests[second].WaitAsync(timeout);
					await secondHandler.PlatformView.AssertContainsColor(Colors.Lime, secondHandler.MauiContext);

					using var redStream = OpenRedImageStream();
					firstLoad.SetResult(redStream);
					await firstRequest.WaitAsync(timeout);

					Assert.Equal(0, firstLoadedCount);
					Assert.Equal(0, firstFailedCount);
					Assert.False(first.IsLoading);
					Assert.Same(secondSource, second.Source);
					Assert.False(second.IsLoading);
					Assert.Equal(1, secondLoadedCount);
					Assert.Equal(0, secondFailedCount);
					await secondHandler.PlatformView.AssertContainsColor(Colors.Lime, secondHandler.MauiContext);
				}
				finally
				{
					firstLoad.TrySetCanceled();
				}
			});
		}

		[Fact]
		public async Task LoadingPlaceholderCompletingLateDoesNotOverwriteRequestedImage()
		{
			var requests = TrackSourceRequests();
			var placeholderStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			var placeholderLoad = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
			var image = new Image
			{
				WidthRequest = 40,
				HeightRequest = 40,
				LoadingPlaceholder = ImageSource.FromStream(_ =>
				{
					placeholderStarted.TrySetResult();
					return placeholderLoad.Task;
				}),
			};
			var timeout = TimeSpan.FromSeconds(15);
			var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			var loadedCount = 0;
			var failedCount = 0;
			image.ImageLoaded += (_, _) =>
			{
				loadedCount++;
				loaded.TrySetResult();
			};
			image.ImageLoadFailed += (_, _) => failedCount++;

			await CreateHandlerAndAddToWindow<ImageHandler>(image, async handler =>
			{
				try
				{
					var source = ImageSource.FromFile("green.png");
					image.Source = source;
					var request = requests[image];
					await placeholderStarted.Task.WaitAsync(timeout);
					await loaded.Task.WaitAsync(timeout);
					await handler.PlatformView.AssertContainsColor(Colors.Lime, handler.MauiContext);

					using var redStream = OpenRedImageStream();
					placeholderLoad.SetResult(redStream);
					await request.WaitAsync(timeout);

					await handler.PlatformView.AssertContainsColor(Colors.Lime, handler.MauiContext);
					Assert.Same(source, image.Source);
					Assert.False(image.IsLoading);
					Assert.Equal(1, loadedCount);
					Assert.Equal(0, failedCount);
				}
				finally
				{
					placeholderLoad.TrySetCanceled();
				}
			});
		}

		[Fact]
		public async Task BrokenErrorPlaceholderDoesNotRaiseSecondFailure()
		{
			var requests = TrackSourceRequests();
			var placeholderStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			var placeholderLoad = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
			var image = new Image
			{
				WidthRequest = 40,
				HeightRequest = 40,
				ErrorPlaceholder = ImageSource.FromStream(_ =>
				{
					placeholderStarted.TrySetResult();
					return placeholderLoad.Task;
				}),
			};
			var timeout = TimeSpan.FromSeconds(15);
			var failures = new List<Exception>();
			var loadedCount = 0;
			image.ImageLoadFailed += (_, args) => failures.Add(args.Exception);
			image.ImageLoaded += (_, _) => loadedCount++;

			await CreateHandlerAndAddToWindow<ImageHandler>(image, async handler =>
			{
				try
				{
					var sourceError = new IOException("Requested image unavailable.");
					var source = ImageSource.FromStream(_ => Task.FromException<Stream>(sourceError));
					image.Source = source;
					var request = requests[image];
					await placeholderStarted.Task.WaitAsync(timeout);
					Assert.Same(sourceError, Assert.Single(failures));

					placeholderLoad.SetException(new IOException("Error placeholder unavailable."));
					await request.WaitAsync(timeout);

					Assert.Same(sourceError, Assert.Single(failures));
					Assert.Equal(0, loadedCount);
					Assert.Same(source, image.Source);
					Assert.False(image.IsLoading);
				}
				finally
				{
					placeholderLoad.TrySetCanceled();
				}
			});
		}

		static Stream OpenRedImageStream() =>
			Assert.IsAssignableFrom<Stream>(typeof(ImageTests).Assembly.GetManifestResourceStream("red-embedded.png"));

		static bool HasPlatformImage(ImageHandler handler)
		{
#if ANDROID
			return handler.PlatformView.Drawable is not null;
#elif WINDOWS
			return handler.PlatformView.Source is not null;
#else
			return handler.PlatformView.Image is not null;
#endif
		}

		[Fact]
		public async Task ImageWithUndefinedSizeAndWithBackgroundSetRenders()
		{
			SetupBuilder();
			var layout = new VerticalStackLayout();

			var image = new Image
			{
				Background = Colors.Black,
				Source = "red.png",
			};

			layout.Add(image);

#if WINDOWS
			// On Windows, use CreateHandlerAndAddToWindow to ensure the correct window context
			await CreateHandlerAndAddToWindow<LayoutHandler>(layout, async handler =>
			{
				await image.WaitUntilLoaded();
				await handler.ToPlatform().AssertContainsColor(Colors.Red, handler.MauiContext);
			});
#else
			// On iOS/MacCatalyst, use the original approach to avoid timeout issues
			await InvokeOnMainThreadAsync(async () =>
			{
				var handler = CreateHandler<LayoutHandler>(layout);
				await image.WaitUntilLoaded();
				await handler.ToPlatform().AssertContainsColor(Colors.Red, MauiContext);
			});
#endif
		}

		[Fact]
		[Description("The BackgroundColor of a Image should match with native background color")]
		public async Task ImageBackgroundColorConsistent()
		{
			var expected = Colors.AliceBlue;
			var image = new Image()
			{
				BackgroundColor = expected,
				HeightRequest = 100,
				WidthRequest = 200
			};

			await ValidateHasColor(image, expected, typeof(ImageHandler));
		}
	}
}