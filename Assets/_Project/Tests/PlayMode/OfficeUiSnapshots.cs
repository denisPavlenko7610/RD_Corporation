#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RD.Corporation.Tests
{
	// Renders the office scene and its UI into PNG files for visual review. Set RD_UI_SNAPSHOT_DIR to enable it.
	// Run through Tools/Capture-UiSnapshots.ps1.
	public sealed class OfficeUiSnapshots
	{
		private const string ScenePath = "Assets/_Project/Scenes/OfficePreview.unity";
		private const string DirectoryVariable = "RD_UI_SNAPSHOT_DIR";
		private readonly string[] _allTabs = { "orders", "team", "build", "platform", "operations", "city" };
		private string _profile;

		[SetUp]
		public void ConfigureProfile()
		{
			_profile = "OfficeSnapshot-" + Guid.NewGuid().ToString("N");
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
				Directory.Delete(directory, recursive: true);
		}

		[UnityTest]
		[Timeout(600000)]
		public IEnumerator CapturesTheOfficeInterface()
		{
			string output = Environment.GetEnvironmentVariable(DirectoryVariable);
			if (string.IsNullOrEmpty(output))
				Assert.Ignore($"Set {DirectoryVariable} to capture interface snapshots.");

			Directory.CreateDirectory(output);
			foreach (string state in new[] { "fresh", "mid" })
			{
				if (state == "mid")
					WriteProfile(MidGameState());

				Debug.Log("Loading state " + state);
				yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

				UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
				VisualElement root = document.rootVisualElement;
				PanelSettings settings = document.panelSettings;
				Camera camera = Camera.main;
				yield return WaitUntil(() =>
					root.Q<Button>("tab-city").enabledInHierarchy && root.Q<Label>("budget").text.Length > 0
				);

				RenderTexture sceneTarget = null;
				RenderTexture uiTarget = null;
				settings.clearColor = true;
				settings.colorClearValue = Color.clear;
				try
				{
					foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(400, 720), new Vector2Int(720, 400) })
					{
						UnityEngine.Object.Destroy(sceneTarget);
						UnityEngine.Object.Destroy(uiTarget);
						sceneTarget = new RenderTexture(size.x, size.y, 24);
						uiTarget = new RenderTexture(size.x, size.y, 24);
						camera.targetTexture = sceneTarget;
						settings.targetTexture = uiTarget;
						yield return WaitUntil(() => Mathf.Abs(root.worldBound.width - size.x) < 2f);
						yield return new WaitForSecondsRealtime(0.4f);

						bool portrait = size.y > size.x;
						bool compact = size.x == 720;
						foreach (string locale in compact ? new[] { "en" } : new[] { "en", "ru" })
						{
							yield return SelectLocale(root, locale);
							foreach (string tab in compact ? new[] { "orders", "team", "build" } : locale == "en" ? _allTabs : new[] { "orders", "team", "build" })
							{
								Submit(root.Q<Button>("tab-" + tab));
								yield return new WaitForSecondsRealtime(0.6f);
								string name = $"{state}-{(portrait ? "portrait" : compact ? "compact" : "landscape")}-{locale}-{tab}.png";
								yield return Capture(Path.Combine(output, name), sceneTarget, uiTarget);
							}

							if (state == "fresh")
							{
								Submit(root.Q<Button>("settings"));
								yield return new WaitForSecondsRealtime(0.6f);
								VisualElement preferences = root.Q("settingsPanel");
								Assert.That(root.Q("deskPanel").ClassListContains("desk-settings-open"), Is.True);
								Assert.That(preferences.worldBound.height, Is.GreaterThan(80f),
									$"Settings layout {preferences.layout}, world {preferences.worldBound}, display {preferences.resolvedStyle.display}, " +
									$"position {preferences.resolvedStyle.position}, style class {preferences.ClassListContains("settings-panel")}, " +
									$"parent {preferences.parent.layout}, desk {root.Q("deskPanel").layout}, workspace {root.Q("deskContent").layout}.");
								Submit(root.Q<Button>("askResetSave"));
								Assert.That(root.Q("resetSaveConfirm").ClassListContains("is-open"), Is.True);
								yield return new WaitForSecondsRealtime(0.6f);
								string orientation = portrait ? "portrait" : compact ? "compact" : "landscape";
								yield return Capture(Path.Combine(output, $"fresh-{orientation}-{locale}-settings.png"), sceneTarget, uiTarget);
								Submit(root.Q<Button>("settings"));
							}

							if (state == "mid" && !compact && locale == "en")
							{
								Submit(root.Q<Button>("tab-build"));
								Submit(root.Q<Button>("build-Desk"));
								foreach ((string cell, string label) in new[] { ("cell-1-4", "invalid"), ("cell-6-1", "valid") })
								{
									Submit(root.Q<Button>(cell));
									yield return new WaitForSecondsRealtime(0.6f);
									string orientation = portrait ? "portrait" : "landscape";
									yield return Capture(Path.Combine(output, $"{state}-{orientation}-en-draft-{label}.png"), sceneTarget, uiTarget);
								}
							}
						}

						yield return SelectLocale(root, "en");
					}
				}
				finally
				{
					camera.targetTexture = null;
					settings.targetTexture = null;
					UnityEngine.Object.Destroy(sceneTarget);
					UnityEngine.Object.Destroy(uiTarget);
				}
			}
		}

		private static IEnumerator SelectLocale(VisualElement root, string locale)
		{
			Button build = root.Q<Button>("tab-build");
			bool english = build.text == "Build";
			if (english != (locale == "en"))
				Submit(root.Q<Button>("language"));

			yield return WaitUntil(() => (build.text == "Build") == (locale == "en"));
			yield return new WaitForSecondsRealtime(0.3f);
		}

		private static IEnumerator Capture(string path, RenderTexture sceneTarget, RenderTexture uiTarget)
		{
			yield return null;
			yield return null;

			Debug.Log("Capturing " + Path.GetFileName(path));
			Texture2D scene = ReadBack(sceneTarget);
			Texture2D ui = ReadBack(uiTarget);
			Color32[] background = scene.GetPixels32();
			Color32[] overlay = ui.GetPixels32();
			for (int index = 0; index < background.Length; index++)
			{
				Color32 top = overlay[index];
				float inverse = 1f - top.a / 255f;
				background[index] = new Color32(
					(byte)Mathf.Min(255, top.r + background[index].r * inverse),
					(byte)Mathf.Min(255, top.g + background[index].g * inverse),
					(byte)Mathf.Min(255, top.b + background[index].b * inverse),
					255
				);
			}

			scene.SetPixels32(background);
			scene.Apply();
			File.WriteAllBytes(path, scene.EncodeToPNG());
			UnityEngine.Object.Destroy(scene);
			UnityEngine.Object.Destroy(ui);
		}

		private static Texture2D ReadBack(RenderTexture source)
		{
			RenderTexture previous = RenderTexture.active;
			RenderTexture.active = source;
			Texture2D texture = new(source.width, source.height, TextureFormat.RGBA32, false);
			texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
			texture.Apply();
			RenderTexture.active = previous;
			return texture;
		}

		private static CompanyState MidGameState()
		{
			CompanyState state = CompanySimulation.Create(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Advance(338);
			state.Reputation = 6;
			simulation.Build(FurnitureKind.Desk, 5, 4, 0);
			simulation.Hire(3);
			int reuse = state.Orders.First(order => order.Stage == OrderStage.Offered && order.TemplateId is 1 or 3).Id;
			simulation.Accept(reuse);
			simulation.Advance(260);
			return state;
		}

		private void WriteProfile(CompanyState state)
		{
			string directory = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(directory);
			File.WriteAllText(Path.Combine(directory, "company.json"), JsonUtility.ToJson(state));
		}

		private void AssignProfile(Scene scene, LoadSceneMode mode)
		{
			if (scene.path != ScenePath)
				return;

			OfficePreview preview = UnityEngine.Object.FindAnyObjectByType<OfficePreview>();
			SerializedObject settings = new(preview);
			settings.FindProperty("_profileFolder").stringValue = _profile;
			settings.ApplyModifiedPropertiesWithoutUndo();
		}

		private static void Submit(Button button)
		{
			using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
			submit.target = button;
			button.SendEvent(submit);
		}

		private static IEnumerator WaitUntil(Func<bool> ready)
		{
			double deadline = Time.realtimeSinceStartupAsDouble + 15;
			while (!ready() && Time.realtimeSinceStartupAsDouble < deadline)
				yield return null;

			Assert.That(ready(), Is.True, "The office panel did not reach the expected state.");
		}
	}
}
#endif
