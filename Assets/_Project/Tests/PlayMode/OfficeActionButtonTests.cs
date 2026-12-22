using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RD.Corporation.Tests
{
	public sealed class OfficeActionButtonTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/OfficePreview.unity";
		private string _profile;

		[SetUp]
		public void ConfigureProfile()
		{
			_profile = "OfficeActionButton-" + Guid.NewGuid().ToString("N");
			SceneManager.sceneLoaded += AssignProfile;
		}

		[TearDown]
		public void RemoveProfile()
		{
			SceneManager.sceneLoaded -= AssignProfile;
			PlayerPrefs.DeleteKey("rd.corporation." + _profile + ".language");
			PlayerPrefs.DeleteKey("rd.corporation." + _profile + ".tutorial.office-intro-v1");
			string directory = Path.Combine(Application.persistentDataPath, _profile);
			if (Directory.Exists(directory))
			{
				Directory.Delete(directory, recursive: true);
			}
		}

		[UnityTest]
		[Timeout(600000)]
		public IEnumerator RebindingAndActionStatesUseOneClickHandler()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			Assert.That(document, Is.Not.Null);
			VisualElement root = document.rootVisualElement;
			int firstActionCalls = 0;
			int latestActionCalls = 0;
			OfficeActionButton button = new("rebind-test", "Submit", () => firstActionCalls++);
			try
			{
				root.Add(button);
				yield return null;
				OfficeActionButton zoomIn = root.Q<OfficeActionButton>("zoomIn");
				OfficeActionButton zoomOut = root.Q<OfficeActionButton>("zoomOut");
				OfficeActionButton resetCamera = root.Q<OfficeActionButton>("resetCamera");
				Assert.That(zoomIn, Is.Not.Null);
				Assert.That(zoomOut, Is.Not.Null);
				Assert.That(resetCamera, Is.Not.Null);
				Assert.That(zoomIn.tooltip, Is.Not.Empty);
				Assert.That(zoomOut.tooltip, Is.Not.Empty);
				Assert.That(resetCamera.tooltip, Is.Not.Empty);
				Assert.That(zoomIn.focusable, Is.True);
				Assert.That(zoomIn.tabIndex, Is.EqualTo(0));
				Assert.That(zoomIn.worldBound.height, Is.GreaterThanOrEqualTo(44f));
				yield return new WaitUntil(() => root.Q("tutorialHelp") != null);

				string initialZoomInLabel = zoomIn.text;
				string initialTutorialHelpLabel = root.Q<OfficeActionButton>("tutorialHelp").text;
				string alternateZoomInLabel = initialZoomInLabel == "Zoom in" ? "Приблизить" : "Zoom in";
				string alternateTutorialHelpLabel = initialTutorialHelpLabel == "Guide" ? "Обучение" : "Guide";
				Button language = root.Q<Button>("language");
				Assert.That(language.enabledSelf, Is.True);
				Submit(language);
				yield return new WaitUntil(() =>
					zoomIn.text == alternateZoomInLabel &&
					root.Q<OfficeActionButton>("tutorialHelp").text == alternateTutorialHelpLabel
				);
				Assert.That(zoomIn.tooltip, Is.EqualTo(alternateZoomInLabel));
				Assert.That(zoomOut.tooltip, Is.EqualTo(alternateZoomInLabel == "Zoom in" ? "Zoom out" : "Отдалить"));
				Assert.That(resetCamera.tooltip, Is.EqualTo(alternateZoomInLabel == "Zoom in" ? "Reset view" : "Сбросить вид"));
				Assert.That(root.Q<OfficeActionButton>("tutorialHelp").tooltip, Is.EqualTo(alternateTutorialHelpLabel));
				Submit(language);
				yield return new WaitUntil(() =>
					zoomIn.text == initialZoomInLabel &&
					root.Q<OfficeActionButton>("tutorialHelp").text == initialTutorialHelpLabel
				);
				Assert.That(resetCamera.tooltip, Is.EqualTo(initialZoomInLabel == "Zoom in" ? "Reset view" : "Сбросить вид"));

				button.Bind(() => latestActionCalls++);
				button.Bind(() => latestActionCalls++);
				Submit(button);

				Assert.That(firstActionCalls, Is.Zero);
				Assert.That(latestActionCalls, Is.EqualTo(1));

				root.Remove(button);
				yield return null;
				root.Add(button);
				yield return null;
				Submit(button);
				Assert.That(latestActionCalls, Is.EqualTo(2), "Reattachment must not duplicate the click callback.");

				button.SetEligibility(false, "An available desk is required.");
				Submit(button);
				Assert.That(button.tooltip, Is.EqualTo("An available desk is required."));
				Assert.That(latestActionCalls, Is.EqualTo(2));

				button.SetEligibility(true);
				button.SetBusy(true, "Submitting the request.");
				Submit(button);
				Assert.That(button.tooltip, Is.EqualTo("Submitting the request."));
				Assert.That(latestActionCalls, Is.EqualTo(2));

				button.SetBusy(false);
				Submit(button);
				Assert.That(latestActionCalls, Is.EqualTo(3));

				int rapidSubmitCalls = 0;
				button.Bind(() =>
				{
					rapidSubmitCalls++;
					button.SetBusy(true, "Submitting the request.");
				});
				Submit(button);
				Submit(button);
				Assert.That(rapidSubmitCalls, Is.EqualTo(1));

				button.Dispose();
				Submit(button);
				Assert.That(rapidSubmitCalls, Is.EqualTo(1), "Disposed controls must no longer invoke their action.");
			}
			finally
			{
				button.Dispose();
				root.Remove(button);
			}
		}

		private static void Submit(Button button)
		{
			using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
			submit.target = button;
			button.SendEvent(submit);
		}

		private void AssignProfile(Scene scene, LoadSceneMode mode)
		{
			if (scene.path != ScenePath)
			{
				return;
			}

			OfficePreview preview = UnityEngine.Object.FindAnyObjectByType<OfficePreview>();
			Assert.That(preview, Is.Not.Null);
			SerializedObject settings = new(preview);
			settings.FindProperty("_profileFolder").stringValue = _profile;
			settings.ApplyModifiedPropertiesWithoutUndo();
		}
	}
}