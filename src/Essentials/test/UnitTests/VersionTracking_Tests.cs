#nullable enable
using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Xunit;

namespace Tests
{
	public class VersionTracking_Tests
	{
		[Fact]
		public void FirstInstalledVersionSurvivesDowngradeToOriginalVersion()
		{
			var preferences = new MemoryPreferences();
			_ = new VersionTrackingImplementation(preferences, new AppVersion("1.0", "100"));
			_ = new VersionTrackingImplementation(preferences, new AppVersion("2.0", "200"));

			var downgraded = new VersionTrackingImplementation(preferences, new AppVersion("1.0", "100"));

			Assert.Equal("2.0", downgraded.PreviousVersion);
			Assert.Equal("1.0", downgraded.FirstInstalledVersion);
		}

		sealed class AppVersion(string version, string build) : IAppInfo
		{
			public string PackageName => "audit.versiontracking";
			public string Name => "Audit";
			public string VersionString => version;
			public Version Version => Version.Parse(VersionString);
			public string BuildString => build;
			public AppTheme RequestedTheme => AppTheme.Unspecified;
			public AppPackagingModel PackagingModel => AppPackagingModel.Packaged;
			public LayoutDirection RequestedLayoutDirection => default;
			public void ShowSettingsUI() => throw new NotSupportedException();
		}

		sealed class MemoryPreferences : IPreferences
		{
			readonly Dictionary<(string Key, string? Container), object?> values = new();

			public bool ContainsKey(string key, string? sharedName = null) =>
				values.ContainsKey((key, sharedName));

			public void Remove(string key, string? sharedName = null) =>
				values.Remove((key, sharedName));

			public void Clear(string? sharedName = null) =>
				throw new NotSupportedException();

			public void Set<T>(string key, T value, string? sharedName = null) =>
				values[(key, sharedName)] = value;

			public T Get<T>(string key, T defaultValue, string? sharedName = null) =>
				values.TryGetValue((key, sharedName), out var value) && value is T typed ? typed : defaultValue;
		}
	}
}
