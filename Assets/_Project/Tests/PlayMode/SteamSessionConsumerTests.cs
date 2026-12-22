#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
			DestroyInterfaces();
		}

		// The office scene outlives its test, including tests of other fixtures.
		private static void DestroyInterfaces()
		{
			UIDocument document;
			while ((document = UnityEngine.Object.FindAnyObjectByType<UIDocument>()) != null)
				UnityEngine.Object.DestroyImmediate(document.gameObject);
		}

		[TearDown]
		public void RemoveTemporaryProfile()
		{
			DestroyInterfaces();

			if (_consumer != null)
			{
				UnityEngine.Object.DestroyImmediate(_consumer.gameObject);
			}

			PlayerPrefs.DeleteKey(_settingsPrefix + "language");
			PlayerPrefs.DeleteKey(_settingsPrefix + "reduceMotion");
			PlayerPrefs.DeleteKey(_settingsPrefix + "officeVolume");
			if (Directory.Exists(_directory))
			{
				Directory.Delete(_directory, recursive: true);
			}
		}

		[UnityTest]
		public IEnumerator OpensTheSelectedSlotInTheOfficeScene()
		{
			Task startTask = CreateAndOpenSelectedSlotAsync();
			while (!startTask.IsCompleted)
				yield return null;

			if (startTask.IsFaulted)
			{
				throw startTask.Exception;
			}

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

		[UnityTest]
		public IEnumerator HudSpeedPauseAndMenuControlActiveTime()
		{
			Task startTask = CreateAndOpenSelectedSlotAsync();
			while (!startTask.IsCompleted)
				yield return null;

			if (startTask.IsFaulted)
			{
				throw startTask.Exception;
			}

			VisualElement root = null;
			yield return WaitUntil(() =>
			{
				UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
				root = document == null ? null : document.rootVisualElement;
				return root?.Q<Button>("speed-4") != null && !string.IsNullOrEmpty(root.Q<Label>("clock").text);
			});

			Label date = root.Q<Label>("clock");
			string firstWeek = date.text;
			Assert.That(root.Q<Label>("era").text, Is.EqualTo("Indie Studio"));
			Assert.That(root.Q<Button>("speed-1").ClassListContains("speed-selected"), Is.True);

			Click(root.Q<Button>("speed-4"));
			Assert.That(root.Q<Button>("speed-4").ClassListContains("speed-selected"), Is.True);
			yield return WaitUntil(() => date.text != firstWeek);

			// The menu stops time and keeps the chosen speed for later.
			Click(root.Q<Button>("settings"));
			string menuWeek = date.text;
			yield return new WaitForSecondsRealtime(6f);
			Assert.That(date.text, Is.EqualTo(menuWeek), "Time moved while the menu was open.");
			Click(root.Q<Button>("settings"));
			Assert.That(root.Q<Button>("speed-4").ClassListContains("speed-selected"), Is.True);
			yield return WaitUntil(() => date.text != menuWeek);

			Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
			try
			{
				yield return Press(keyboard, Key.Space);
				Assert.That(root.Q<Button>("speed-pause").ClassListContains("speed-selected"), Is.True, "Space did not pause.");
				string pausedWeek = date.text;
				yield return new WaitForSecondsRealtime(6f);
				Assert.That(date.text, Is.EqualTo(pausedWeek), "Time moved while paused.");

				yield return Press(keyboard, Key.Digit2);
				Assert.That(root.Q<Button>("speed-2").ClassListContains("speed-selected"), Is.True, "Key 2 did not select 2×.");
				Assert.That(root.Q<Button>("speed-pause").ClassListContains("speed-selected"), Is.False);
			}
			finally
			{
				InputSystem.RemoveDevice(keyboard);
			}
		}

		[UnityTest]
		public IEnumerator GameWizardKeepsTheDraftAndCreatesOneProject()
		{
			Task startTask = CreateAndOpenSelectedSlotAsync();
			while (!startTask.IsCompleted)
				yield return null;

			if (startTask.IsFaulted)
			{
				throw startTask.Exception;
			}

			VisualElement root = null;
			yield return WaitUntil(() =>
			{
				UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
				root = document == null ? null : document.rootVisualElement;
				return root?.Q<Button>("new-game") != null;
			});

			Click(root.Q<Button>("new-game"));
			VisualElement wizard = root.Q("wizard");
			Assert.That(wizard.ClassListContains("wizard-open"), Is.True);
			Assert.That(root.Q<Button>("wizardCreate").enabledSelf, Is.False, "A project needs a name.");

			root.Q<TextField>("wizardName").value = "Robot Garden";
			Click(root.Q<Button>("genre-adventure"));
			root.Q<SliderInt>("wizardGameplay").value = 50;
			yield return null;
			Assert.That(root.Q<Button>("wizardCreate").enabledSelf, Is.False, "Priorities no longer add up to 100.");

			Click(root.Q<Button>("wizardClose"));
			Assert.That(wizard.ClassListContains("wizard-open"), Is.False);
			Assert.That(root.focusController.focusedElement, Is.SameAs(root.Q<Button>("new-game")));
			Click(root.Q<Button>("new-game"));
			Assert.That(root.Q("officeLayout").enabledInHierarchy, Is.False);
			Assert.That(root.Q<TextField>("wizardName").value, Is.EqualTo("Robot Garden"), "Closing lost the draft.");
			Assert.That(root.Q<Button>("genre-adventure").ClassListContains("choice-selected"), Is.True);

			root.Q<SliderInt>("wizardTechnology").value = 20;
			yield return null;
			Assert.That(root.Q<Button>("wizardCreate").enabledSelf, Is.True);
			Click(root.Q<Button>("wizardCreate"));
			yield return WaitUntil(() => root.Q("project-1") != null);

			Assert.That(wizard.ClassListContains("wizard-open"), Is.False);
			Assert.That(root.Q("project-2"), Is.Null);
			Assert.That(root.Q<Label>("budget").text, Is.EqualTo("1,234 cr"), "Creating a concept must not charge.");
			Click(root.Q<Button>("new-game"));
			Assert.That(root.Q<TextField>("wizardName").value, Is.Empty);
		}

		private static void Click(Button button)
		{
			using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
			submit.target = button;
			button.SendEvent(submit);
		}

		private static IEnumerator Press(Keyboard keyboard, Key key)
		{
			InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
			yield return null;
			yield return null;
			InputSystem.QueueStateEvent(keyboard, new KeyboardState());
			yield return null;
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