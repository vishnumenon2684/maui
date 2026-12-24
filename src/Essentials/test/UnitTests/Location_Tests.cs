using System;
using Microsoft.Maui.Devices.Sensors;
using Xunit;

namespace Tests
{
	public class Location_Tests
	{
		[Fact]
		public void ConstructorWrapsLongitudeIntoDocumentedRange()
		{
			var location = new Location(0, 181, DateTimeOffset.UnixEpoch);

			Assert.Equal(-179, location.Longitude);
		}
	}
}
