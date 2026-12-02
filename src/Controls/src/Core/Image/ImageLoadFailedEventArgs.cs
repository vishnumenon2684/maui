#nullable enable
using System;

namespace Microsoft.Maui.Controls
{
	/// <summary>Provides details about a failure to load an image.</summary>
	public sealed class ImageLoadFailedEventArgs : EventArgs
	{
		internal ImageLoadFailedEventArgs(Exception exception) => Exception = exception;

		/// <summary>Gets the exception that caused the image load to fail.</summary>
		public Exception Exception { get; }
	}
}
