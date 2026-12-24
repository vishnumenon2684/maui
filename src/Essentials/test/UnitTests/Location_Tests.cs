using System;
using Microsoft.Maui.Devices.Sensors;
using Xunit;

namespace Tests
{
	public class Location_Tests
	{
		[Fact]
		public void ConstructorRejectsNaNLatitude()
		{
			Assert.Throws<ArgumentOutOfRangeException>("latitude",
				() => new Location(double.NaN, 0, DateTimeOffset.UnixEpoch));
		}
	}
}
