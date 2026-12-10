using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;

namespace RD.Corporation.Tests
{
	public sealed class SteamBuildProfileTests
	{
		private string _directory;

		[SetUp]
		public void CreateDirectory()
		{
			_directory = Path.Combine(Path.GetTempPath(), "RD-Corporation-Tests", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_directory);
		}

		[TearDown]
		public void DeleteDirectory()
		{
			Directory.Delete(_directory, recursive: true);
		}

		[Test]
		public void DemoAndFullProfilesUseSeparateFoldersAndSettings()
		{
			SteamBuildProfile demo = SteamBuildProfile.Demo;
			SteamBuildProfile full = SteamBuildProfile.Full;

			Assert.That(SteamBuildProfile.SaveSchemaVersion, Is.EqualTo(1));
			Assert.That(demo.MaximumEraCount, Is.EqualTo(1));
			Assert.That(full.MaximumEraCount, Is.EqualTo(4));
			Assert.That(demo.GetSaveDirectory(_directory), Is.EqualTo(Path.Combine(_directory, "Steam", "Demo")));
			Assert.That(full.GetSaveDirectory(_directory), Is.EqualTo(Path.Combine(_directory, "Steam", "Full")));
			Assert.That(demo.GetSaveDirectory(_directory), Is.Not.EqualTo(full.GetSaveDirectory(_directory)));
			Assert.That(demo.SettingsPrefix, Is.Not.EqualTo(full.SettingsPrefix));
		}

		[Test]
		public void SteamProfileDoesNotResolveToOrModifyLegacyV08Save()
		{
			string legacyDirectory = Path.Combine(_directory, SteamBuildProfile.LegacyV08ProfileFolder);
			Directory.CreateDirectory(legacyDirectory);
			string legacyPath = Path.Combine(legacyDirectory, "company.json");
			string legacyContents = "legacy save fixture";
			File.WriteAllText(legacyPath, legacyContents);

			string steamDirectory = SteamBuildProfile.Demo.GetSaveDirectory(_directory);

			Assert.That(steamDirectory, Is.Not.EqualTo(legacyDirectory));
			Assert.That(Directory.Exists(steamDirectory), Is.False);
			Assert.That(File.ReadAllText(legacyPath), Is.EqualTo(legacyContents));
		}

		[Test]
		public void InvalidEditionIsRejected()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => SteamBuildProfile.ForEdition((SteamBuildEdition)2));
		}

		[TestCase("SteamDemo", "RD_STEAM_DEMO")]
		[TestCase("SteamFull", "RD_STEAM_FULL")]
		public void SteamBuildProfilesOverrideGlobalScenesWithSteamOnlyScenes(string profileName, string expectedDefine)
		{
			string path = $"Assets/_Project/Settings/BuildProfiles/{profileName}.asset";
			BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);

			Assert.That(profile, Is.Not.Null);
			Assert.That(profile.overrideGlobalScenes, Is.True);
			Assert.That(profile.scenes.Select(scene => scene.path), Is.EquivalentTo(new[]
			{
				"Assets/_Project/Scenes/SteamEntryPoint.unity",
				"Assets/_Project/Scenes/SteamOffice.unity"
			}));
			Assert.That(profile.scenes.All(scene => scene.enabled), Is.True);
			Assert.That(profile.scriptingDefines, Is.EquivalentTo(new[] { expectedDefine }));
		}
	}
}