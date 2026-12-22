#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Unity.Profiling;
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
		private const string ArtDirectionPath = "Assets/_Project/Tests/PlayMode/OfficeArtDirection.uxml";
		private const string ThemeGalleryPath = "Assets/_Project/Tests/PlayMode/ThemeTokenGallery.uxml";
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
			{
				Directory.Delete(directory, recursive: true);
			}
		}

		[UnityTest]
		[Timeout(600000)]
		public IEnumerator CapturesTheOfficeInterface()
		{
			string output = Environment.GetEnvironmentVariable(DirectoryVariable);
			if (string.IsNullOrEmpty(output))
			{
				Assert.Ignore($"Set {DirectoryVariable} to capture interface snapshots.");
			}

			Directory.CreateDirectory(output);
			foreach (string state in new[] { "fresh", "mid" })
			{
				if (state == "mid")
				{
					WriteProfile(MidGameState());
				}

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

							if (state == "mid")
							{
								Submit(root.Q<Button>("tab-orders"));
								Submit(root.Q<Button>("new-game"));
								root.Q<TextField>("wizardName").value = "Robot Garden";
								yield return new WaitForSecondsRealtime(0.6f);
								string orientation = portrait ? "portrait" : compact ? "compact" : "landscape";
								yield return Capture(Path.Combine(output, $"wizard-{orientation}-{locale}.png"), sceneTarget, uiTarget);
								Submit(root.Q<Button>("wizardDiscard"));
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

		[UnityTest]
		public IEnumerator CapturesTheOfficeArtDirection()
		{
			string output = Environment.GetEnvironmentVariable(DirectoryVariable);
			if (string.IsNullOrEmpty(output))
			{
				Assert.Ignore($"Set {DirectoryVariable} to capture interface snapshots.");
			}

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			UIDocument legacy = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			VisualElement legacyRoot = legacy.rootVisualElement;
			Camera camera = Camera.main;
			yield return WaitUntil(() => legacyRoot.Q<Label>("budget").text.Length > 0);
			yield return SelectLocale(legacyRoot, "en");

			VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ArtDirectionPath);
			Assert.That(tree, Is.Not.Null);

			PanelSettings legacySettings = legacy.panelSettings;
			PanelSettings fixtureSettings = UnityEngine.Object.Instantiate(legacySettings);
			fixtureSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
			fixtureSettings.scale = 1f;
			GameObject fixtureObject = new("Office art direction");
			fixtureObject.SetActive(false);
			UIDocument fixture = fixtureObject.AddComponent<UIDocument>();
			fixture.panelSettings = fixtureSettings;
			fixture.visualTreeAsset = tree;
			fixtureSettings.clearColor = true;
			fixtureSettings.colorClearValue = Color.clear;

			RenderTexture originalCameraTarget = camera.targetTexture;
			RenderTexture originalLegacyTarget = legacySettings.targetTexture;
			bool originalLegacyClearColor = legacySettings.clearColor;
			Color originalLegacyClearValue = legacySettings.colorClearValue;
			legacySettings.clearColor = true;
			legacySettings.colorClearValue = Color.clear;

			try
			{
				fixtureObject.SetActive(true);
				VisualElement root = fixture.rootVisualElement;
				VisualElement shell = root.Q("shell");
				VisualElement modal = root.Q("modal-scrim");

				Vector2Int[] sizes = { new(1280, 720), new(1920, 1080) };
				foreach (Vector2Int size in sizes)
				{
					RenderTexture sceneTarget = new(size.x, size.y, 24);
					RenderTexture legacyTarget = new(size.x, size.y, 24);
					RenderTexture fixtureTarget = new(size.x, size.y, 24);
					try
					{
						camera.targetTexture = sceneTarget;
						legacySettings.targetTexture = legacyTarget;
						fixtureSettings.targetTexture = fixtureTarget;
						string directory = Path.Combine(output, "en", $"{size.x}x{size.y}");
						Directory.CreateDirectory(directory);

						shell.EnableInClassList("fixture-compact", size.x < 1600);
						modal.style.display = DisplayStyle.None;
						float expectedWidth = fixtureTarget.width / fixtureSettings.scale;
						float expectedHeight = fixtureTarget.height / fixtureSettings.scale;
						yield return WaitUntil(
							() =>
								Mathf.Abs(shell.worldBound.width - expectedWidth) < 2f &&
								Mathf.Abs(shell.worldBound.height - expectedHeight) < 2f,
							() =>
							{
								RenderTexture target = fixtureSettings.targetTexture;
								return $"Art direction panel is {shell.worldBound.width}x{shell.worldBound.height}, " +
									$"expected {expectedWidth}x{expectedHeight} logical pixels at scale " +
									$"{fixtureSettings.scale} for target {target.width}x{target.height}.";
							}
						);
						Button textColorSource = root.Q("dock").Q<Button>();
						Assert.That(textColorSource, Is.Not.Null);
						Color iconTint = textColorSource.resolvedStyle.color;
						Image[] dockIcons = root.Query<Image>(className: Button.imageUSSClassName).ToList().ToArray();
						Assert.That(dockIcons, Has.Length.EqualTo(6), "The dock should contain six navigation icons.");
						foreach (Image dockIcon in dockIcons)
							dockIcon.tintColor = iconTint;

						yield return Capture(Path.Combine(directory, "legacy-office.png"), sceneTarget, legacyTarget);
						yield return Capture(Path.Combine(directory, "S05-office.png"), sceneTarget, fixtureTarget);

						modal.style.display = DisplayStyle.Flex;
						yield return null;

						root.Q<Button>("cancel-modal").Focus();
						yield return Capture(Path.Combine(directory, "S05-modal.png"), sceneTarget, fixtureTarget);
					}
					finally
					{
						camera.targetTexture = originalCameraTarget;
						legacySettings.targetTexture = originalLegacyTarget;
						fixtureSettings.targetTexture = null;
						UnityEngine.Object.Destroy(sceneTarget);
						UnityEngine.Object.Destroy(legacyTarget);
						UnityEngine.Object.Destroy(fixtureTarget);
					}
				}
			}
			finally
			{
				legacySettings.clearColor = originalLegacyClearColor;
				legacySettings.colorClearValue = originalLegacyClearValue;
				fixtureObject.SetActive(false);
				UnityEngine.Object.Destroy(fixtureObject);
				UnityEngine.Object.Destroy(fixtureSettings);
			}
		}

		[UnityTest]
		[Timeout(600000)]
		public IEnumerator ThemeTokenStatesMeetContrastTargetsAndCaptureAtDesktopResolutions()
		{
			string output = Environment.GetEnvironmentVariable(DirectoryVariable);
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			UIDocument legacy = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			VisualElement legacyRoot = legacy.rootVisualElement;
			PanelSettings legacySettings = legacy.panelSettings;
			Camera camera = Camera.main;
			Assert.That(camera, Is.Not.Null);
			Assert.That(
				legacySettings.scaleMode,
				Is.EqualTo(PanelScaleMode.ConstantPixelSize),
				"Office UI scale should use the documented ConstantPixelSize strategy."
			);

			VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ThemeGalleryPath);
			Assert.That(tree, Is.Not.Null, "The theme gallery UXML must be imported.");

			PanelSettings fixtureSettings = UnityEngine.Object.Instantiate(legacySettings);
			fixtureSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
			fixtureSettings.scale = 1f;
			fixtureSettings.clearColor = true;
			fixtureSettings.colorClearValue = Color.clear;
			GameObject fixtureObject = new("Theme token gallery");
			fixtureObject.SetActive(false);
			UIDocument fixture = fixtureObject.AddComponent<UIDocument>();
			fixture.panelSettings = fixtureSettings;
			fixture.visualTreeAsset = tree;
			OfficeActionButton[] buttonSamples = Array.Empty<OfficeActionButton>();

			RenderTexture originalCameraTarget = camera.targetTexture;
			RenderTexture originalLegacyTarget = legacySettings.targetTexture;
			float originalLegacyScale = legacySettings.scale;
			bool originalLegacyClearColor = legacySettings.clearColor;
			Color originalLegacyClearValue = legacySettings.colorClearValue;
			legacySettings.clearColor = true;
			legacySettings.colorClearValue = Color.clear;

			try
			{
				fixtureObject.SetActive(true);
				VisualElement root = fixture.rootVisualElement;
				StyleSheet officeStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/UI/OfficePreview.uss");
				Assert.That(officeStyles, Is.Not.Null, "The office icon stylesheet must be imported.");
				root.styleSheets.Add(officeStyles);
				buttonSamples = PopulateButtonGallery(root);
				PopulateIndicatorGallery(root);
				Button focusButton = root.Q<Button>("theme-focus");
				Assert.That(focusButton, Is.Not.Null);

				foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) })
				{
					RenderTexture sceneTarget = new(size.x, size.y, 24);
					RenderTexture legacyTarget = new(size.x, size.y, 24);
					RenderTexture fixtureTarget = new(size.x, size.y, 24);
					try
					{
						camera.targetTexture = sceneTarget;
						legacySettings.targetTexture = legacyTarget;
						fixtureSettings.targetTexture = fixtureTarget;
						float expectedScale = Mathf.Clamp(
							Mathf.Min(size.x / 1920f, size.y / 1080f),
							1f,
							1.5f
						);
						float expectedLogicalWidth = size.x / expectedScale;
						float expectedLogicalHeight = size.y / expectedScale;

						yield return WaitUntil(
							() =>
								Mathf.Abs(root.worldBound.width - size.x) < 2f &&
								Mathf.Abs(root.worldBound.height - size.y) < 2f &&
								Mathf.Abs(legacySettings.scale - expectedScale) < 0.02f &&
								Mathf.Abs(legacyRoot.worldBound.width - expectedLogicalWidth) < 2f &&
								Mathf.Abs(legacyRoot.worldBound.height - expectedLogicalHeight) < 2f,
							() =>
								$"Theme gallery {root.worldBound.size}, office {legacyRoot.worldBound.size}, " +
								$"scale {legacySettings.scale}, expected {expectedScale} at {size.x}x{size.y}, " +
								$"logical size {expectedLogicalWidth}x{expectedLogicalHeight}."
						);
						if (size.x == 1920)
						{
							Assert.That(
								root.Q("theme-kpi").worldBound.y,
								Is.EqualTo(root.Q("theme-normal-card").worldBound.y).Within(2f),
								"All theme samples should fit in one row at 1920x1080."
							);
						}

						focusButton.Focus();
						yield return null;
						AssertThemeContrast(root);
						AssertButtonGallery(root);
						Assert.That(
							root.Q("theme-normal-card").resolvedStyle.paddingTop,
							Is.EqualTo(16f).Within(0.1f),
							"Panel spacing must resolve from the shared spacing tokens."
						);
						Assert.That(
							root.Q<Button>("theme-normal").resolvedStyle.fontSize,
							Is.EqualTo(16f).Within(0.1f),
							"Button typography must resolve from the shared body token."
						);
						Assert.That(
							root.Q<Label>("theme-kpi-value").resolvedStyle.fontSize,
							Is.EqualTo(24f).Within(0.1f),
							"KPI typography must resolve from the shared KPI token."
						);
						OfficeActionButton iconButton = root.Q<OfficeActionButton>("component-icon");
						iconButton.Focus();
						yield return null;
						Assert.That(iconButton.resolvedStyle.borderTopWidth, Is.EqualTo(2f).Within(0.1f));
						Assert.That(
							root.Q("button-component-grid").worldBound.yMax,
							Is.LessThanOrEqualTo(root.worldBound.yMax + 1f),
							"The button gallery must remain within the viewport."
						);

						if (!string.IsNullOrEmpty(output))
						{
							Directory.CreateDirectory(output);
							yield return Capture(
								Path.Combine(output, $"theme-tokens-{size.x}x{size.y}.png"),
								sceneTarget,
								fixtureTarget
							);
						}
					}
					finally
					{
						camera.targetTexture = originalCameraTarget;
						legacySettings.targetTexture = originalLegacyTarget;
						fixtureSettings.targetTexture = null;
						UnityEngine.Object.Destroy(sceneTarget);
						UnityEngine.Object.Destroy(legacyTarget);
						UnityEngine.Object.Destroy(fixtureTarget);
					}
				}
			}
			finally
			{
				foreach (OfficeActionButton button in buttonSamples)
					button.Dispose();

				camera.targetTexture = originalCameraTarget;
				legacySettings.targetTexture = originalLegacyTarget;
				legacySettings.scale = originalLegacyScale;
				legacySettings.clearColor = originalLegacyClearColor;
				legacySettings.colorClearValue = originalLegacyClearValue;
				fixtureObject.SetActive(false);
				UnityEngine.Object.Destroy(fixtureObject);
				UnityEngine.Object.Destroy(fixtureSettings);
			}
		}

		[UnityTest]
		public IEnumerator CapturesTheLegacyUiBaseline()
		{
			string output = Environment.GetEnvironmentVariable(DirectoryVariable);
			if (string.IsNullOrEmpty(output))
			{
				Assert.Ignore($"Set {DirectoryVariable} to capture interface snapshots.");
			}

			CompanyState state = CompanySimulation.Create(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 42);
			state.Chapter = CampaignChapter.ProductStudio;
			CompanySimulation simulation = new(state);
			for (int z = 0; z < OfficeGrid.Depth && state.Employees.Count < 6; z++)
			{
				for (int x = 0; x < OfficeGrid.Width && state.Employees.Count < 6; x++)
				{
					if (simulation.Build(FurnitureKind.Desk, x, z, 0))
					{
						Assert.That(simulation.Hire(state.Employees.Count + 1), Is.True, "The fixture hire failed.");
					}
				}
			}

			Assert.That(state.Employees.Count, Is.EqualTo(6));
			WriteProfile(state);
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			VisualElement root = document.rootVisualElement;
			PanelSettings settings = document.panelSettings;
			RenderTexture previousTarget = settings.targetTexture;
			RenderTexture target = new(1280, 720, 24);
			settings.targetTexture = target;
			try
			{
				yield return WaitUntil(() =>
					root.Q("officeEmployees").childCount == 6 && Mathf.Abs(root.worldBound.width - 1280) < 2f
				);
				yield return SelectLocale(root, "en");
				yield return new WaitForSecondsRealtime(1f);

				Directory.CreateDirectory(output);
				(int ElementCount, int MaximumDepth) hierarchy = WriteHierarchy(
					root,
					Path.Combine(output, "legacy-ui-hierarchy.csv")
				);
				using StreamWriter trace = new(Path.Combine(output, "legacy-six-staff.csv"));
				trace.WriteLine("frame,scenario,main_thread_ns,gc_allocated_bytes");
				using ProfilerRecorder cpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
				using ProfilerRecorder gc = ProfilerRecorder.StartNew(
					ProfilerCategory.Memory,
					"GC Allocated In Frame",
					1
				);
				Assert.That(cpu.Valid && gc.Valid, Is.True, "The CPU and allocation counters must both be available.");

				yield return null;
				yield return null;

				(long Cpu, long Gc)[] samples = new (long, long)[180];
				for (int index = 0; index < samples.Length; index++)
				{
					if (index == 60)
					{
						Submit(root.Q<Button>("tab-team"));
					}
					if (index == 120)
					{
						Submit(root.Q<Button>("tab-orders"));
					}

					yield return null;

					samples[index] = (cpu.LastValue, gc.LastValue);
				}

				Assert.That(samples.Any(sample => sample.Cpu > 0), Is.True, "The profiler must report CPU samples.");
				for (int index = 0; index < samples.Length; index++)
				{
					string scenario = index == 60 ? "open-team" :
						index == 120 ? "open-orders" :
						index < 60 || index > 120 ? "orders" : "team";
					trace.WriteLine($"{index},{scenario},{samples[index].Cpu},{samples[index].Gc}");
				}

				WriteProfileSummary(output, samples, hierarchy, root);
				Assert.That(
					File.Exists(Path.Combine(output, "legacy-six-staff-summary.csv")),
					Is.True,
					"The profiler summary must be written alongside the frame trace."
				);
				Assert.That(
					File.Exists(Path.Combine(output, "legacy-ui-hierarchy-summary.csv")),
					Is.True,
					"The hierarchy summary must be written alongside the hierarchy trace."
				);
			}
			finally
			{
				settings.targetTexture = previousTarget;
				UnityEngine.Object.Destroy(target);
			}
		}

		// Captures the definition-backed build catalog of a Steam save; the legacy OfficePreview scene has no definitions.
		[UnityTest]
		[Timeout(300000)]
		public IEnumerator CapturesTheSteamBuildCatalog()
		{
			string output = Environment.GetEnvironmentVariable(DirectoryVariable);
			if (string.IsNullOrEmpty(output))
			{
				Assert.Ignore($"Set {DirectoryVariable} to capture interface snapshots.");
			}

			Directory.CreateDirectory(output);
			string id = Guid.NewGuid().ToString("N");
			string directory = Path.Combine(Application.persistentDataPath, "SteamCatalogSnapshot-" + id);
			string settingsPrefix = "rd.corporation.catalog-snapshot-" + id + ".";
			SteamSessionConsumer consumer = null;
			RenderTexture sceneTarget = null;
			RenderTexture uiTarget = null;
			Camera camera = null;
			PanelSettings settings = null;
			try
			{
				System.Threading.Tasks.Task<SteamSessionConsumer> start = OpenSteamSlotAsync(directory, settingsPrefix);
				while (!start.IsCompleted)
					yield return null;

				if (start.IsFaulted)
				{
					throw start.Exception;
				}

				consumer = start.Result;
				yield return WaitUntil(() =>
				{
					UIDocument candidate = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
					Label budget = candidate == null ? null : candidate.rootVisualElement.Q<Label>("budget");
					return budget != null && budget.text.Length > 0 && candidate.rootVisualElement.Q<Button>("tab-build") != null;
				});

				UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
				VisualElement root = document.rootVisualElement;
				settings = document.panelSettings;
				camera = Camera.main;
				settings.clearColor = true;
				settings.colorClearValue = Color.clear;
				foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(400, 720) })
				{
					UnityEngine.Object.Destroy(sceneTarget);
					UnityEngine.Object.Destroy(uiTarget);
					sceneTarget = new RenderTexture(size.x, size.y, 24);
					uiTarget = new RenderTexture(size.x, size.y, 24);
					camera.targetTexture = sceneTarget;
					settings.targetTexture = uiTarget;
					yield return WaitUntil(() => Mathf.Abs(root.worldBound.width - size.x) < 2f);
					yield return new WaitForSecondsRealtime(0.4f);
					string prefix = $"steam-{size.x}x{size.y}";
					foreach (string locale in size.x == 1280 ? new[] { "en", "ru" } : new[] { "en" })
					{
						yield return SelectLocale(root, locale);
						Submit(root.Q<Button>("tab-build"));
						Submit(root.Q<Button>("build-filter-all"));
						yield return new WaitForSecondsRealtime(0.6f);
						yield return Capture(Path.Combine(output, $"{prefix}-{locale}-catalog.png"), sceneTarget, uiTarget);
					}

					yield return SelectLocale(root, "en");
					Submit(root.Q<Button>("build-filter-Comfort"));
					yield return new WaitForSecondsRealtime(0.6f);
					yield return Capture(Path.Combine(output, $"{prefix}-en-comfort.png"), sceneTarget, uiTarget);
					Submit(root.Q<Button>("build-filter-all"));
					Submit(root.Q<Button>("build-QaStand"));
					Submit(root.Q<Button>("cell-5-2"));
					yield return new WaitForSecondsRealtime(0.6f);
					yield return Capture(Path.Combine(output, $"{prefix}-en-draft.png"), sceneTarget, uiTarget);
					GameObject ghost = GameObject.Find("Placement ghost");
					Assert.That(ghost, Is.Not.Null, "The draft did not show its prefab ghost.");
					Assert.That(ghost.GetComponentsInChildren<Collider>(true).Where(collider => collider.enabled), Is.Empty,
						"The placement ghost must not block picking of its own cells.");
					Submit(root.Q<Button>("cancel-build"));
					foreach ((string kind, string cell) in new[] { ("Plant", "cell-6-3"), ("Sofa", "cell-4-2") })
					{
						Submit(root.Q<Button>($"build-{kind}"));
						Submit(root.Q<Button>(cell));
						yield return new WaitForSecondsRealtime(0.4f);
						Submit(root.Q<Button>("confirm-build"));
						yield return new WaitForSecondsRealtime(0.4f);
					}

					yield return Capture(Path.Combine(output, $"{prefix}-en-placed.png"), sceneTarget, uiTarget);
				}
			}
			finally
			{
				if (camera != null)
				{
					camera.targetTexture = null;
				}
				if (settings != null)
				{
					settings.targetTexture = null;
				}

				UnityEngine.Object.Destroy(sceneTarget);
				UnityEngine.Object.Destroy(uiTarget);
				if (consumer != null)
				{
					UnityEngine.Object.DestroyImmediate(consumer.gameObject);
				}

				foreach (string key in new[] { "language", "reduceMotion", "officeVolume" })
					PlayerPrefs.DeleteKey(settingsPrefix + key);

				if (Directory.Exists(directory))
				{
					Directory.Delete(directory, recursive: true);
				}
			}
		}

		private static async System.Threading.Tasks.Task<SteamSessionConsumer> OpenSteamSlotAsync(string directory, string settingsPrefix)
		{
			long utcSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utcSeconds, 42);
			state.Finance.OpeningCash = 600;
			state.Finance.Cash = 600;
			CompanySaveSlots slots = new(directory);
			CompanySaveSlot slot = await slots.CreateSlotAsync("Catalog Studio", state, utcSeconds);
			CompanySave save = await slots.OpenSlotAsync(slot.Id, utcSeconds, confirmBackupRecovery: false);
			SteamSessionConsumer consumer = SteamSessionConsumer.Create(null, SteamBuildProfile.Demo, settingsPrefix);
			bool started = await consumer.StartSessionAsync(slot, save);
			Assert.That(started, Is.True);
			return consumer;
		}

		private static IEnumerator SelectLocale(VisualElement root, string locale)
		{
			Button build = root.Q<Button>("tab-build");
			bool english = build.text == "Build";
			if (english != (locale == "en"))
			{
				Submit(root.Q<Button>("language"));
			}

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

		private static (int ElementCount, int MaximumDepth) WriteHierarchy(VisualElement root, string path)
		{
			int elementCount = 0;
			int maximumDepth = 0;
			using StreamWriter hierarchy = new(path);
			hierarchy.WriteLine("depth,type,name,child_count,class_names");
			WriteHierarchyNode(root, hierarchy, 0, ref elementCount, ref maximumDepth);
			return (elementCount, maximumDepth);
		}

		private static void WriteHierarchyNode(
			VisualElement element,
			StreamWriter hierarchy,
			int depth,
			ref int elementCount,
			ref int maximumDepth
		)
		{
			elementCount++;
			maximumDepth = Math.Max(maximumDepth, depth);
			string classes = string.Join("|", element.GetClasses());
			hierarchy.WriteLine(
				$"{depth},{EscapeCsv(element.GetType().Name)},{EscapeCsv(element.name)},{element.childCount},{EscapeCsv(classes)}"
			);

			foreach (VisualElement child in element.Children())
				WriteHierarchyNode(child, hierarchy, depth + 1, ref elementCount, ref maximumDepth);
		}

		private static void WriteProfileSummary(
			string output,
			(long Cpu, long Gc)[] samples,
			(int ElementCount, int MaximumDepth) hierarchy,
			VisualElement root
		)
		{
			using StreamWriter summary = new(Path.Combine(output, "legacy-six-staff-summary.csv"));
			summary.WriteLine("metric,unit,sample_count,min,p50_nearest_rank,p95_nearest_rank,max,total");
			WriteMetricSummary(
				summary,
				"main_thread",
				"ns",
				samples.Select(sample => sample.Cpu).Where(value => value > 0).ToArray()
			);
			WriteMetricSummary(
				summary,
				"gc_allocated_in_frame",
				"bytes_per_frame",
				samples.Select(sample => sample.Gc).ToArray()
			);

			using StreamWriter hierarchySummary = new(Path.Combine(output, "legacy-ui-hierarchy-summary.csv"));
			hierarchySummary.WriteLine("visual_elements,max_depth,employee_rows,viewport_width,viewport_height");
			hierarchySummary.WriteLine(
				$"{hierarchy.ElementCount},{hierarchy.MaximumDepth},{root.Q("officeEmployees").childCount}," +
				$"{Mathf.RoundToInt(root.worldBound.width)},{Mathf.RoundToInt(root.worldBound.height)}"
			);
		}

		private static void WriteMetricSummary(StreamWriter summary, string metric, string unit, long[] values)
		{
			Array.Sort(values);
			int medianIndex = (50 * values.Length + 99) / 100 - 1;
			int percentile95Index = (95 * values.Length + 99) / 100 - 1;
			long total = values.Sum();
			summary.WriteLine(
				$"{metric},{unit},{values.Length},{values[0]},{values[medianIndex]},{values[percentile95Index]},{values[^1]},{total}"
			);
		}

		private static string EscapeCsv(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";

		private static void AssertThemeContrast(VisualElement root)
		{
			Button normal = root.Q<Button>("theme-normal");
			Button hover = root.Q<Button>("theme-hover");
			Button focus = root.Q<Button>("theme-focus");
			Button primary = root.Q<Button>("theme-primary");
			VisualElement normalCard = root.Q("theme-normal-card");
			VisualElement focusCard = root.Q("theme-focus-card");
			VisualElement selected = root.Q("theme-selected");
			VisualElement error = root.Q("theme-error");
			VisualElement warning = root.Q("theme-warning");
			VisualElement shell = root.Q("theme-shell-card");

			AssertContrast(normal.resolvedStyle.color, normal.resolvedStyle.backgroundColor, 4.5f, "Normal button");
			AssertContrast(hover.resolvedStyle.color, hover.resolvedStyle.backgroundColor, 4.5f, "Hover button");
			AssertContrast(primary.resolvedStyle.color, primary.resolvedStyle.backgroundColor, 4.5f, "Primary button");
			Assert.That(primary.worldBound.height, Is.GreaterThanOrEqualTo(44f), "Primary actions must use the 44px control token.");
			Assert.That(focus.resolvedStyle.borderTopWidth, Is.EqualTo(2f).Within(0.1f));
			AssertContrast(focus.resolvedStyle.borderTopColor, focusCard.resolvedStyle.backgroundColor, 3f, "Focus ring");
			AssertContrast(
				root.Q<Label>("theme-selected-label").resolvedStyle.color,
				selected.resolvedStyle.backgroundColor,
				4.5f,
				"Selected state"
			);
			AssertContrast(
				root.Q<Label>("theme-error-label").resolvedStyle.color,
				error.resolvedStyle.backgroundColor,
				4.5f,
				"Error state"
			);
			AssertContrast(
				root.Q<Label>("theme-warning-label").resolvedStyle.color,
				warning.resolvedStyle.backgroundColor,
				4.5f,
				"Warning state"
			);
			AssertContrast(
				normal.resolvedStyle.borderTopColor,
				normalCard.resolvedStyle.backgroundColor,
				3f,
				"Primary control border"
			);
			AssertContrast(
				root.Q<Label>("theme-shell-label").resolvedStyle.color,
				shell.resolvedStyle.backgroundColor,
				4.5f,
				"Shell text"
			);
		}

		private static OfficeActionButton[] PopulateButtonGallery(VisualElement root)
		{
			OfficeActionButton secondary = new("component-secondary", "Open panel", () => { });
			OfficeActionButton primary = new(
				"component-primary",
				"Save changes",
				() => { },
				OfficeButtonVariant.Primary
			);
			OfficeActionButton destructive = new(
				"component-destructive",
				"Delete draft",
				() => { },
				OfficeButtonVariant.Destructive
			);
			OfficeActionButton compact = new("component-compact", "Details", () => { }, compact: true);
			OfficeActionButton icon = new(
				"component-icon",
				"Open help",
				() => { },
				tooltip: "Show help and controls.",
				icon: "help"
			);
			OfficeActionButton disabled = new("component-disabled", "Confirm", () => { });
			disabled.SetEligibility(false, "Not enough credits to confirm.");
			OfficeActionButton busy = new("component-busy", "Save changes", () => { });
			busy.SetBusy(true, "Saving changes.");

			root.Q("button-secondary-host").Add(secondary);
			root.Q("button-primary-host").Add(primary);
			root.Q("button-destructive-host").Add(destructive);
			root.Q("button-compact-host").Add(compact);
			root.Q("button-icon-host").Add(icon);
			root.Q("button-disabled-host").Add(disabled);
			root.Q("button-busy-host").Add(busy);
			return new[] { secondary, primary, destructive, compact, icon, disabled, busy };
		}

		private static void PopulateIndicatorGallery(VisualElement root)
		{
			VisualElement host = root.Q("theme-indicator-host");
			OfficeKpi actual = new(
				"Monthly net",
				"0",
				"cr",
				"+25 cr",
				"vs prior month",
				"Actual settled ledger; not a forecast."
			)
			{
				name = "kpi-zero"
			};
			actual.Q<Label>("kpi-value").name = "theme-kpi-value";
			OfficeKpi unknown = new("Runway", null, "months") { name = "kpi-unknown" };
			OfficeStatusChip status = new(
				"QA is waiting",
				"warning",
				OfficeStatusTone.Warning,
				() => { },
				"Open the QA queue."
			)
			{
				name = "status-qa"
			};
			status.AddToClassList("theme-indicator-chip");

			host.Add(actual);
			host.Add(unknown);
			host.Add(status);
		}

		private static void AssertButtonGallery(VisualElement root)
		{
			OfficeActionButton primary = root.Q<OfficeActionButton>("component-primary");
			OfficeActionButton destructive = root.Q<OfficeActionButton>("component-destructive");
			OfficeActionButton compact = root.Q<OfficeActionButton>("component-compact");
			OfficeActionButton icon = root.Q<OfficeActionButton>("component-icon");
			OfficeActionButton disabled = root.Q<OfficeActionButton>("component-disabled");
			OfficeActionButton busy = root.Q<OfficeActionButton>("component-busy");

			Assert.That(primary.ClassListContains("rd-button--primary"), Is.True);
			Assert.That(primary.worldBound.height, Is.GreaterThanOrEqualTo(44f));
			AssertContrast(destructive.resolvedStyle.color, destructive.resolvedStyle.backgroundColor, 4.5f, "Destructive button");
			Assert.That(compact.worldBound.height, Is.GreaterThanOrEqualTo(32f));
			Assert.That(compact.worldBound.height, Is.LessThan(40f));
			Assert.That(icon.text, Is.EqualTo("Open help"));
			Assert.That(icon.tooltip, Is.EqualTo("Show help and controls."));
			Assert.That(icon.focusable, Is.True);
			Assert.That(icon.tabIndex, Is.EqualTo(0));
			Assert.That(icon.worldBound.width, Is.GreaterThanOrEqualTo(44f));
			Assert.That(icon.Q("component-icon-icon"), Is.Not.Null);
			Assert.That(disabled.IsEligible, Is.False);
			Assert.That(disabled.enabledSelf, Is.False);
			Assert.That(disabled.tooltip, Is.EqualTo("Not enough credits to confirm."));
			Assert.That(busy.IsBusy, Is.True);
			Assert.That(busy.enabledSelf, Is.False);
			Assert.That(busy.tooltip, Is.EqualTo("Saving changes."));
			Assert.That(busy.ClassListContains("rd-button--busy"), Is.True);
			Assert.That(busy.text, Is.EqualTo("Save changes…"));

			OfficeKpi actual = root.Q<OfficeKpi>("kpi-zero");
			OfficeKpi unknown = root.Q<OfficeKpi>("kpi-unknown");
			OfficeStatusChip status = root.Q<OfficeStatusChip>("status-qa");
			Assert.That(actual.Q<Label>("theme-kpi-value").text, Is.EqualTo("0"));
			Assert.That(actual.Q<Label>("kpi-unit").text, Is.EqualTo("cr"));
			Assert.That(actual.Q<Label>("kpi-delta").text, Is.EqualTo("+25 cr"));
			Assert.That(actual.Q<Label>("kpi-period").text, Is.EqualTo("vs prior month"));
			Assert.That(unknown.Q<Label>("kpi-value").text, Is.EqualTo("—"));
			Assert.That(unknown.ClassListContains("rd-kpi--unknown"), Is.True);
			Assert.That(status.ClassListContains("rd-status-chip--warning"), Is.True);
			Assert.That(status.Q<Label>("status-chip-text").text, Is.EqualTo("QA is waiting"));
			Assert.That(status.Q("status-chip-icon").ClassListContains("icon-warning"), Is.True);
			Assert.That(status.Q<Button>("status-chip-link").text, Is.EqualTo("QA is waiting"));
			AssertContrast(
				status.Q<Label>("status-chip-text").resolvedStyle.color,
				status.resolvedStyle.backgroundColor,
				4.5f,
				"Warning status chip"
			);
		}

		private static void AssertContrast(Color foreground, Color background, float minimum, string label)
		{
			float ratio = ContrastRatio(foreground, background);
			Assert.That(
				ratio,
				Is.GreaterThanOrEqualTo(minimum),
				$"{label} contrast was {ratio:F2}:1; expected at least {minimum:F1}:1."
			);
		}

		private static float ContrastRatio(Color first, Color second)
		{
			float firstLuminance = RelativeLuminance(first);
			float secondLuminance = RelativeLuminance(second);
			float lighter = Mathf.Max(firstLuminance, secondLuminance);
			float darker = Mathf.Min(firstLuminance, secondLuminance);
			return (lighter + 0.05f) / (darker + 0.05f);
		}

		private static float RelativeLuminance(Color color)
		{
			return 0.2126f * Linearize(color.r) +
				0.7152f * Linearize(color.g) +
				0.0722f * Linearize(color.b);
		}

		private static float Linearize(float component) => component <= 0.04045f
			? component / 12.92f
			: Mathf.Pow((component + 0.055f) / 1.055f, 2.4f);

		private void WriteProfile(CompanyState state)
		{
			string directory = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(directory);
			File.WriteAllText(Path.Combine(directory, "company.json"), JsonUtility.ToJson(state));
		}

		private void AssignProfile(Scene scene, LoadSceneMode mode)
		{
			if (scene.path != ScenePath)
			{
				return;
			}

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

		private static IEnumerator WaitUntil(Func<bool> ready, Func<string> failureMessage = null)
		{
			double deadline = Time.realtimeSinceStartupAsDouble + 15;
			while (!ready() && Time.realtimeSinceStartupAsDouble < deadline)
				yield return null;

			string message = failureMessage == null
				? "The office panel did not reach the expected state."
				: failureMessage();
			Assert.That(ready(), Is.True, message);
		}
	}
}
#endif
