using System;
using System.IO;
using System.Threading.Tasks;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using Microsoft.Maui.DeviceTests.Stubs;
using Microsoft.Maui.Graphics;
using Xunit;

namespace Microsoft.Maui.DeviceTests
{
	public partial class UriImageSourceServiceTests
	{
		[Theory]
		[InlineData(100, 100)]
		[InlineData(800, 400)]
		public async Task LoadingIntoImageViewDownsamplesWithoutUpscaling(int sourceSize, int expectedSize)
		{
			var filename = CreateBitmapFile(sourceSize, sourceSize, Colors.Red);
			try
			{
				await InvokeOnMainThreadAsync(async () =>
				{
					using var view = new ImageView(MauiProgram.DefaultContext)
					{
						LayoutParameters = new ViewGroup.LayoutParams(400, 400)
					};
					var source = new UriImageSourceStub(new UriBuilder(Uri.UriSchemeFile, "") { Path = filename }.Uri);
					using var result = await new UriImageSourceService()
						.LoadDrawableAsync(source, view)
						.WaitAsync(TimeSpan.FromSeconds(10));
					var bitmap = Assert.IsType<BitmapDrawable>(view.Drawable).Bitmap;
					Assert.Equal(expectedSize, bitmap.Width);
					Assert.Equal(expectedSize, bitmap.Height);
				});
			}
			finally
			{
				File.Delete(filename);
			}
		}

		[Theory]
		[InlineData(typeof(FileImageSourceStub))]
		[InlineData(typeof(FontImageSourceStub))]
		[InlineData(typeof(StreamImageSourceStub))]
		public async Task ThrowsForIncorrectTypes(Type type)
		{
			var service = new UriImageSourceService();

			var imageSource = (ImageSourceStub)Activator.CreateInstance(type);

			await Assert.ThrowsAsync<InvalidCastException>(() => service.GetDrawableAsync(imageSource, MauiProgram.DefaultContext));
		}
	}
}