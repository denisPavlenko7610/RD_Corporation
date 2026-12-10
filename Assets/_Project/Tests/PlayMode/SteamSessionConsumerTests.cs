#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RD.Corporation.Tests
{
	public sealed class SteamSessionConsumerTests
	{
		private string _directory;
		private string _settingsPrefix;
		private SteamSessionConsumer _consumer;

		[SetUp]
		public void CreateTemporaryProfile()
		{
			string id = Guid.NewGuid().ToString("N");
			_directory = Path.Combine(Application.persistentDataPath, "SteamSessionConsumerTest-" + id);
			_settingsPrefix = "rd.corporation.session-test-" + id + ".";
		}

		[TearDown]
		public void RemoveTemporaryProfile()
		{
			if (_consumer != null)
				UnityEngine.Object.DestroyImmediate(_consumer.gameObject);

			PlayerPrefs.DeleteKey(_settingsPrefix + "language");
			PlayerPrefs.DeleteKey(_settingsPrefix + "reduceMotion");
			PlayerPrefs.DeleteKey(_settingsPrefix + "officeVolume");
			if (Directory.Exists(_directory))
				Directory.Delete(_directory, recursive: true);
		}

		[UnityTest]
		public IEnumerator OpensTheSelectedSlotInTheOfficeScene()
		{
			Task startTask = CreateAndOpenSelectedSlotAsync();
			while (!startTask.IsCompleted)
				yield return null;

			if (startTask.IsFaulted)
				throw startTask.Exception;

			yield return WaitUntil(() =>
			{
				UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
				Label budget = document == null ? null : document.rootVisualElement.Q<Label>("budget");
				return budget != null && budget.text == "1,234 cr";
			});

			UIDocument officeDocument = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			Assert.That(officeDocument.rootVisualElement.Q<Label>("budget").text, Is.EqualTo("1,234 cr"));
			Assert.That(officeDocument.rootVisualElement.Q("deskPanel").enabledInHierarchy, Is.True);
		}

		private async Task CreateAndOpenSelectedSlotAsync()
		{
			long utcSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utcSeconds, 42);
			state.Finance.OpeningCash = 1234;
			state.Finance.Cash = 1234;
			CompanySaveSlots slots = new(_directory);
			CompanySaveSlot slot = await slots.CreateSlotAsync("Selected Studio", state, utcSeconds);
			CompanySave save = await slots.OpenSlotAsync(slot.Id, utcSeconds, confirmBackupRecovery: false);
			_consumer = SteamSessionConsumer.Create(null, SteamBuildProfile.Demo, _settingsPrefix);
			Awaitable<bool> start = _consumer.StartSessionAsync(slot, save);
			Awaitable<bool> duplicateStart = _consumer.StartSessionAsync(slot, save);
			bool started = await start;
			bool duplicateStarted = await duplicateStart;
			Assert.That(started, Is.True);
			Assert.That(duplicateStarted, Is.False);
		}

		private static IEnumerator WaitUntil(Func<bool> ready)
		{
			double deadline = Time.realtimeSinceStartupAsDouble + 10;
			while (!ready() && Time.realtimeSinceStartupAsDouble < deadline)
				yield return null;

			Assert.That(ready(), Is.True, "The office did not display the selected save.");
		}
	}
}
#endif