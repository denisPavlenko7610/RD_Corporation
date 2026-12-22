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
	public sealed class OfficePreviewTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/OfficePreview.unity";
		private string _profile;

		[SetUp]
		public void ConfigureProfile()
		{
			_profile = "OfficePreviewTest-" + Guid.NewGuid().ToString("N");
			SceneManager.sceneLoaded += AssignProfile;
		}

		[TearDown]
		public void RemoveProfile()
		{
			SceneManager.sceneLoaded -= AssignProfile;
			PlayerPrefs.DeleteKey("rd.corporation." + _profile + ".language");
			PlayerPrefs.DeleteKey("rd.corporation." + _profile + ".reduceMotion");
			PlayerPrefs.DeleteKey("rd.corporation." + _profile + ".officeVolume");
			PlayerPrefs.DeleteKey("rd.corporation." + _profile + ".tutorial.office-intro-v1");
			string directory = Path.Combine(Application.persistentDataPath, _profile);
			if (Directory.Exists(directory))
			{
				Directory.Delete(directory, recursive: true);
			}
		}

		[UnityTest]
		public IEnumerator KeepsTheOfficeAndControlsWithinTheirPanelsAtFourScreenSizes()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			VisualElement root = document.rootVisualElement;
			PanelSettings settings = document.panelSettings;
			RenderTexture previousTarget = settings.targetTexture;
			float previousScale = settings.scale;
			RenderTexture target = null;
			try
			{
				Vector2Int[] sizes = { new(1280, 720), new(720, 400), new(400, 720), new(2560, 1440) };
				foreach (Vector2Int size in sizes)
				{
					RenderTexture previous = target;
					target = new RenderTexture(size.x, size.y, 0);
					settings.targetTexture = target;
					UnityEngine.Object.Destroy(previous);
					float referenceWidth = size.x < size.y ? 400f : 1920f;
					float referenceHeight = size.x < size.y ? 720f : 1080f;
					float expectedScale = Mathf.Clamp(
						Mathf.Min(size.x / referenceWidth, size.y / referenceHeight),
						1f,
						1.5f
					);
					float logicalWidth = size.x / expectedScale;
					yield return WaitUntil(
						() =>
							Mathf.Abs(root.worldBound.width - logicalWidth) < 2f &&
							Mathf.Abs(settings.scale - expectedScale) < 0.02f,
						() =>
							$"Viewport {size.x}x{size.y}: scale {settings.scale}, expected {expectedScale}; " +
							$"logical width {root.worldBound.width}, expected {logicalWidth}."
					);
					yield return null;

					VisualElement layout = root.Q("officeLayout");
					VisualElement office = root.Q("officeViewport");
					VisualElement header = root.Q("officeHeader");
					ScrollView inbox = root.Q<ScrollView>("officeInbox");
					VisualElement desk = root.Q("deskPanel");
					VisualElement dock = root.Q("officeDock");
					AssertFits(root, dock);
					Assert.That(desk.worldBound.Overlaps(dock.worldBound), Is.False);
					foreach (Button button in dock.Query<Button>().ToList())
					{
						AssertFits(dock, button);
						Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(42f), button.name);
						Assert.That(button.iconImage.texture, Is.Not.Null, button.name);
					}

					bool portrait = size.y > size.x;
					Assert.That(layout.ClassListContains("portrait"), Is.EqualTo(portrait));
					if (portrait)
					{
						Assert.That(office.worldBound.Overlaps(header.worldBound), Is.False);
						Assert.That(office.worldBound.Overlaps(inbox.worldBound), Is.False);
					}
					Assert.That(
						office.worldBound.Overlaps(desk.worldBound),
						Is.False,
						$"Office overlaps controls at {size}."
					);
					Assert.That(header.worldBound.yMax, Is.LessThanOrEqualTo(inbox.worldBound.yMin + 1f));
					AssertFits(root, desk);
					AssertFits(root, header);
					AssertFits(root, inbox);

					foreach (string label in new string[] { "Build", "Стройка" })
					{
						Button tab = root.Q<Button>("tab-build");
						if (tab.text != label)
						{
							Submit(root.Q<Button>("language"));
						}

						yield return WaitUntil(() => tab.text == label);

						Submit(root.Q<Button>("tab-orders"));
						// Panes slide in over a fraction of a second; measure them once they settle.
						yield return new WaitForSecondsRealtime(0.4f);

						ScrollView orders = root.Q<ScrollView>("ordersPane");
						AssertFits(desk, orders);
						AssertFits(orders.contentContainer, root.Q("order-1"), vertical: false);
						AssertFits(inbox.contentContainer, root.Q("tutorialCard"), vertical: false);

						Submit(tab);
						yield return new WaitForSecondsRealtime(0.4f);

						ScrollView build = root.Q<ScrollView>("build");
						AssertFits(desk, build);
						AssertFits(build.contentContainer, root.Q("cell-5-4"), vertical: false);
					}
				}
			}
			finally
			{
				settings.targetTexture = previousTarget;
				settings.scale = previousScale;
				UnityEngine.Object.Destroy(target);
			}
		}

		private static void AssertFits(VisualElement parent, VisualElement child, bool vertical = true)
		{
			Rect container = parent.worldBound;
			Rect item = child.worldBound;
			Assert.That(item.width, Is.GreaterThan(0f), child.name);
			Assert.That(item.xMin, Is.GreaterThanOrEqualTo(container.xMin - 1f), child.name);
			Assert.That(item.xMax, Is.LessThanOrEqualTo(container.xMax + 1f), child.name);
			if (vertical)
			{
				Assert.That(item.height, Is.GreaterThan(0f), child.name);
				Assert.That(item.yMin, Is.GreaterThanOrEqualTo(container.yMin - 1f), child.name);
				Assert.That(item.yMax, Is.LessThanOrEqualTo(container.yMax + 1f), child.name);
			}
		}

		[UnityTest]
		public IEnumerator SceneRendersOfficeAndAcceptsAnOrderThroughUiToolkit()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			UIDocument document = UnityEngine.Object.FindAnyObjectByType<UIDocument>();
			Assert.That(document, Is.Not.Null);
			Assert.That(document.panelSettings, Is.Not.Null);
			Assert.That(document.visualTreeAsset, Is.Not.Null);
			Assert.That(UnityEngine.Object.FindObjectsByType<MeshRenderer>().Length, Is.GreaterThan(10));
			VisualElement root = document.rootVisualElement;
			Label cash = root.Q<Label>("budget");
			yield return WaitUntil(() => cash.text == "6,000 cr");

			Button qa = root.Q<Button>("qa");
			Assert.That(qa.enabledInHierarchy, Is.True);
			Submit(qa);
			yield return WaitUntil(() => cash.text == "5,550 cr");

			Assert.That(GameObject.Find("QA stand"), Is.Not.Null);

			Button accept = root.Q("order-1").Q<Button>("accept");
			Submit(accept);
			yield return WaitUntil(() => cash.text == "5,950 cr");

			Assert.That(root.Q("order-1").Q<Button>("priority"), Is.Not.Null);
			Assert.That(File.Exists(Path.Combine(Application.persistentDataPath, _profile, "company.json")), Is.True);
		}

		[UnityTest]
		public IEnumerator BuildsAFreeDeskHiresACandidateAndAssignsAnOrderThroughUiToolkit()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr", "Initial company balance did not load.");

			Submit(root.Q<Button>("tab-team"));
			Button[] hireButtons = root.Query<Button>().ToList()
				.Where(button => button.name.StartsWith("hire-", StringComparison.Ordinal))
				.ToArray();
			Assert.That(hireButtons, Is.Not.Empty);
			Assert.That(hireButtons.All(button => !button.enabledInHierarchy), Is.True);

			Submit(root.Q<Button>("tab-build"));
			Submit(root.Q<Button>("build-Desk"));
			Submit(root.Q<Button>("cell-1-4"));
			Assert.That(root.Q<Button>("confirm-build").enabledInHierarchy, Is.False);
			Submit(root.Q<Button>("cell-5-4"));
			Assert.That(root.Q<Button>("confirm-build").enabledInHierarchy, Is.True);
			Submit(root.Q<Button>("confirm-build"));
			yield return WaitUntil(() => root.Q<Label>("budget").text == "5,700 cr", "Building the free desk did not update the budget.");

			Submit(root.Q<Button>("tab-team"));
			Button affordableHire = root.Query<Button>().ToList()
				.First(button => button.name.StartsWith("hire-", StringComparison.Ordinal) && button.enabledInHierarchy);
			Submit(affordableHire);
			yield return WaitUntil(() => root.Q("employee-3") != null, "Hiring did not add employee 3 to Team.");

			Submit(root.Q<Button>("tab-orders"));
			Submit(root.Q("order-1").Q<Button>("accept"));
			yield return WaitUntil(() => root.Q("order-1").Q<Button>("priority") != null, "Accepted order did not appear in the active list.");

			Submit(root.Q<Button>("tab-team"));
			DropdownField assignment = root.Q<DropdownField>("assign-3");
			assignment.value = assignment.choices[1];
			yield return WaitUntil(() => ReadProfile().Employees.Any(item => item.Id == 3 && item.OrderId == 1),
				"Assigning the hired employee did not update the saved order assignment.");
			yield return WaitUntil(() => root.Q("deskPanel").enabledInHierarchy, "The desk stayed locked after the assignment was saved.");

			Assert.That(UnityEngine.GameObject.Find("Employee 3"), Is.Not.Null);
			CompanyState beforeDismissal = ReadProfile();
			int monthlySalary = beforeDismissal.Employees.Single(item => item.Id == 3).Salary;
			long cashBeforeDismissal = beforeDismissal.Finance.Cash;

			Button dismissalButton = root.Q<Button>("dismiss-3");
			int dismissalClickCount = 0;
			dismissalButton.clicked += () => dismissalClickCount++;
			dismissalButton.Focus();
			yield return null;
			Submit(dismissalButton);
			yield return WaitUntil(
				() => root.Q<Button>("dismiss-3")?.text == "Confirm dismissal",
				() =>
				{
					Button button = root.Q<Button>("dismiss-3");
					VisualElement team = root.Q("team");
					string buttonText = button == null ? "<missing>" : button.text;
					string teamDisplay = team == null ? "<missing>" : team.style.display.value.ToString();
					return $"Dismissal confirmation was not rendered: button='{buttonText}', teamDisplay={teamDisplay}, " +
						$"employeeCard={root.Q("employee-3") != null}, enabled={button?.enabledSelf}, clicks={dismissalClickCount}.";
				}
			);

			VisualElement employeeCard = root.Q("employee-3");
			string confirmation = employeeCard.Query<Label>().ToList()
				.Select(label => label.text)
				.First(text => text.Contains("one-month compensation"));
			Assert.That(confirmation, Does.Contain(monthlySalary.ToString()));
			Assert.That(confirmation, Does.Contain("releases assigned work"));
			Assert.That(ReadProfile().Finance.Cash, Is.EqualTo(cashBeforeDismissal));
			Assert.That(ReadProfile().Employees.Any(item => item.Id == 3), Is.True);

			Submit(root.Q<Button>("dismiss-3"));
			yield return WaitUntil(() => !ReadProfile().Employees.Any(item => item.Id == 3),
				"Confirming dismissal did not remove the employee from the save.");

			CompanyState afterDismissal = ReadProfile();
			FinanceTransaction compensation = afterDismissal.Finance.Transactions.Single(item =>
				item.Reason == CashReason.DismissalCompensation);
			Assert.That(compensation.Amount, Is.EqualTo(-monthlySalary));
			Assert.That(afterDismissal.Finance.Cash, Is.EqualTo(cashBeforeDismissal - monthlySalary));
			Assert.That(afterDismissal.Orders.Single(item => item.Id == 1).Active, Is.True);
			Assert.That(FinanceSystem.IsValid(afterDismissal.Finance), Is.True);
		}

		[UnityTest]
		public IEnumerator TrainingStartsFromTheTeamPanel()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr", "Initial company balance did not load.");

			Submit(root.Q<Button>("tab-team"));
			VisualElement employeeCard = root.Q<VisualElement>("employee-1");
			Assert.That(employeeCard.Query<Label>().ToList().Any(item => item.text.Contains("5% faster")), Is.True);
			Button train = root.Q<Button>("train-1");
			Assert.That(train.enabledInHierarchy, Is.True);
			Submit(train);
			yield return WaitUntil(() =>
			{
				CompanyState state = ReadProfile();
				return state.Employees.Any(item => item.Id == 1 && item.TrainingEndsAt > state.GameSeconds) &&
					!root.Q<Button>("train-1").enabledInHierarchy;
			}, "Training did not start or the Team action stayed enabled.");

			CompanyState trained = ReadProfile();
			Assert.That(trained.Finance.Transactions.Count(item => item.Reason == CashReason.Training), Is.EqualTo(1));
		}

		[UnityTest]
		public IEnumerator TeamPanelCanRestAnEmployeeAndToggleTeamCrunch()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Accept(1), Is.True);
			Assert.That(simulation.Assign(1, 1), Is.True);
			state.Employees.Single(item => item.Id == 2).Fatigue = 25;
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,400 cr", "Company profile did not load.");
			Submit(root.Q<Button>("tab-team"));

			Button rest = root.Q<Button>("rest-2");
			Button crunch = root.Q<Button>("team-crunch");
			Assert.That(rest.enabledInHierarchy, Is.True);
			Assert.That(crunch.enabledInHierarchy, Is.True);
			Submit(rest);
			yield return WaitUntil(() => ReadProfile().Employees.Single(item => item.Id == 2).Resting,
				"Rest action did not update the employee state.");
			yield return WaitUntil(() => root.Q<Button>("rest-2").text == "Resume work",
				"Rest action did not update its Team panel label.");

			Submit(root.Q<Button>("team-crunch"));
			yield return WaitUntil(() => ReadProfile().CrunchEndsAt > ReadProfile().GameSeconds &&
				root.Q<Button>("team-crunch").text == "End team crunch",
				"Team crunch did not start or update its Team panel action.");
			Submit(root.Q<Button>("team-crunch"));
			yield return WaitUntil(() => ReadProfile().CrunchEndsAt == 0 &&
				root.Q<Button>("team-crunch").text == "Start team crunch",
				"Team crunch did not stop or update its Team panel action.");
		}

		[UnityTest]
		public IEnumerator ShowsPublishedModulesAndPersistsTheReuseChoice()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Advance(338);
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "3,350 cr");

			Submit(root.Q<Button>("tab-platform"));
			Assert.That(root.Q("module-Slots"), Is.Not.Null);
			Submit(root.Q<Button>("tab-orders"));

			int id = state.Orders.First(order => order.Stage == OrderStage.Offered && order.TemplateId is 1 or 3).Id;
			VisualElement offer = root.Q($"order-{id}");
			Assert.That(offer.Q<Button>("fresh"), Is.Not.Null);
			Assert.That(offer.Q<Button>("accept").text, Is.EqualTo("Reuse and accept"));
			Submit(offer.Q<Button>("accept"));
			yield return WaitUntil(() =>
				ReadProfile().Orders.Any(order => order.Id == id && order.ReusedModules == Capability.Slots)
			);
		}

		[UnityTest]
		public IEnumerator ExpandsTheOfficeAndAcceptsAClientMessageInRussian()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Advance(338);
			state.Reputation = 6;
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "3,350 cr");

			Submit(root.Q<Button>("tab-build"));
			Submit(root.Q<Button>("expand-office"));
			yield return WaitUntil(() => root.Q<Button>("cell-10-4") != null);

			Assert.That(GameObject.Find("Office annex"), Is.Not.Null);
			Assert.That(ReadProfile().Expanded, Is.True);

			Submit(root.Q<Button>("language"));
			yield return WaitUntil(() => root.Q<Button>("tab-build").text == "Стройка");

			Submit(root.Q<Button>("tab-operations"));
			Assert.That(root.Q("office-event"), Is.Not.Null);
			Assert.That(root.Q<Button>("accept-event").text, Is.EqualTo("Принять"));
			Submit(root.Q<Button>("accept-event"));
			yield return WaitUntil(() => ReadProfile().Finance.Transactions.Any(item => item.Reason == CashReason.EventReward));

			Assert.That(ReadProfile().Finance.Transactions.Count(item => item.Reason == CashReason.EventReward), Is.EqualTo(1));
		}

		[UnityTest]
		public IEnumerator QueuesMigrationAndShowsTheSupportBlockerThroughUiToolkit()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1, rush: true);
			simulation.Advance(310);
			simulation.Stabilize(Capability.Slots);
			simulation.Advance(195);
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text.EndsWith("cr") &&
				root.Q<Button>("tab-platform").enabledInHierarchy);

			Submit(root.Q<Button>("tab-platform"));
			Assert.That(root.Q("module-Slots-2"), Is.Not.Null);
			Submit(root.Q<Button>("migrate-1-Slots"));
			yield return WaitUntil(() => ReadProfile().Operations.Any(job => job.ClientId == 1 && job.Version == 2));

			Assert.That(ReadProfile().Orders[0].Pins[0].Version, Is.EqualTo(1));

			yield return WaitUntil(() => root.Q<Button>("tab-operations").enabledInHierarchy);

			Submit(root.Q<Button>("tab-operations"));
			Assert.That(root.Q<Button>("support-build"), Is.Not.Null);
			Assert.That(root.Q<Button>("support-team"), Is.Not.Null);
		}

		[UnityTest]
		public IEnumerator CityShowsChapterGoalsAndSwitchesUnlockedDistrictBoards()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Advance(338);
			simulation.Accept(state.Orders.Single(item => item.TemplateId == 1).Id);
			simulation.Advance(800);
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() =>
				root.Q<Button>("tab-city").enabledInHierarchy && root.Q<Label>("budget").text.EndsWith("cr")
			);

			Submit(root.Q<Button>("tab-city"));
			Assert.That(root.Q("campaign-goals").Query<Label>().First().text, Does.Contain("Product studio"));
			Assert.That(root.Q("market-QuietQuay").Q<Button>("district-QuietQuay"), Is.Null);
			Submit(root.Q<Button>("district-NorthMarket"));
			yield return WaitUntil(() => root.Q<Button>("districtBadge").text.Contains("North Market"));

			Assert.That(ReadProfile().SelectedDistrict, Is.EqualTo(District.NorthMarket));
			OrderState offer = ReadProfile().Orders.First(item => item.Stage == OrderStage.Offered &&
				OrderCatalog.DistrictOf(item.TemplateId) == District.NorthMarket
			);
			Assert.That(root.Q($"order-{offer.Id}").Q<Button>("accept"), Is.Not.Null);
		}

		[UnityTest]
		public IEnumerator HudShowsCompanyStatsAndTheDockFlagsPendingClientMessages()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Advance(338);
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "3,350 cr");

			Assert.That(root.Q<Label>("reputation").text, Is.EqualTo("3"));
			Assert.That(root.Q<Label>("staff").text, Is.EqualTo("2/2"));
			Assert.That(root.Q("statDebt").ClassListContains("stat-hidden"), Is.True);
			Assert.That(root.Q("tab-operations").Q(className: "tab-badge").style.display.value, Is.EqualTo(DisplayStyle.Flex));
			Assert.That(root.Q("tab-orders").Q(className: "tab-badge").style.display.value, Is.EqualTo(DisplayStyle.None));
			foreach (Button tab in root.Q("officeDock").Query<Button>().ToList())
				Assert.That(tab.Q(className: "btn-icon"), Is.Not.Null, tab.name);

			string[] sections = root.Q("orders").Query<Label>(className: "section").ToList().Select(label => label.text).ToArray();
			Assert.That(sections, Is.EqualTo(new[] { "Available contracts", "Completed" }));
			Assert.That(root.Q("order-1").Q(className: "meter"), Is.Not.Null);
		}

		[UnityTest]
		public IEnumerator OfficeTabsNavigateWithArrowKeysAndMaintainSingleTabStop()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			Button orders = root.Q<Button>("tab-orders");
			Button team = root.Q<Button>("tab-team");
			Button city = root.Q<Button>("tab-city");
			yield return WaitUntil(() => orders.ClassListContains("tab-selected"));
			yield return WaitUntil(() => !string.IsNullOrEmpty(root.Q<Label>("budget").text));

			string cash = root.Q<Label>("budget").text;
			Assert.That(orders.focusable, Is.True);
			Assert.That(orders.tabIndex, Is.Zero);
			SendNavigation(orders, NavigationMoveEvent.Direction.Right);
			yield return null;

			Assert.That(team.ClassListContains("tab-selected"), Is.True);
			Assert.That(team.tabIndex, Is.Zero);
			Assert.That(orders.tabIndex, Is.EqualTo(-1));

			SendNavigation(team, NavigationMoveEvent.Direction.Left);
			yield return null;
			Assert.That(orders.ClassListContains("tab-selected"), Is.True);

			SendNavigation(orders, NavigationMoveEvent.Direction.Left);
			yield return null;
			Assert.That(city.ClassListContains("tab-selected"), Is.True);

			SendKey(city, KeyCode.Home);
			yield return null;
			Assert.That(orders.ClassListContains("tab-selected"), Is.True);

			SendKey(orders, KeyCode.End);
			yield return null;
			Assert.That(city.ClassListContains("tab-selected"), Is.True);
			Assert.That(city.tabIndex, Is.Zero);
			Assert.That(root.Q<Label>("budget").text, Is.EqualTo(cash));
		}

		[UnityTest]
		public IEnumerator KpiShowsZeroSeparatelyFromUnknownAndKeepsItsSourceDetails()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			OfficeKpi zero = new("Monthly net", "0", "cr", "+25 cr", "Last month", "Actual settled ledger.");
			OfficeKpi unknown = new("Forecast", null, "cr");
			root.Add(zero);
			root.Add(unknown);
			yield return null;

			Assert.That(zero.Q<Label>("kpi-value").text, Is.EqualTo("0"));
			Assert.That(zero.Q<Label>("kpi-unit").text, Is.EqualTo("cr"));
			Assert.That(zero.Q<Label>("kpi-delta").text, Is.EqualTo("+25 cr"));
			Assert.That(zero.Q<Label>("kpi-period").text, Is.EqualTo("Last month"));
			Assert.That(zero.tooltip, Is.EqualTo("Actual settled ledger."));
			Assert.That(zero.ClassListContains("rd-kpi--unknown"), Is.False);
			Assert.That(unknown.Q<Label>("kpi-value").text, Is.EqualTo("—"));
			Assert.That(unknown.Q<Label>("kpi-unit").style.display.value, Is.EqualTo(DisplayStyle.None));
			Assert.That(unknown.ClassListContains("rd-kpi--unknown"), Is.True);

			unknown.SetValue("0", "cr");
			Assert.That(unknown.Q<Label>("kpi-value").text, Is.EqualTo("0"));
			Assert.That(unknown.ClassListContains("rd-kpi--unknown"), Is.False);
		}

		[UnityTest]
		public IEnumerator StatusChipShowsSemanticIconTextAndOptionalLink()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			int linkCalls = 0;
			OfficeStatusChip chip = new(
				"QA is waiting",
				"warning",
				OfficeStatusTone.Warning,
				() => linkCalls++,
				"Open the QA queue."
			);
			root.Add(chip);
			yield return null;

			Assert.That(chip.ClassListContains("rd-status-chip--warning"), Is.True);
			Assert.That(chip.Q("status-chip-icon").ClassListContains("icon-warning"), Is.True);
			Assert.That(chip.Q<Label>("status-chip-text").text, Is.EqualTo("QA is waiting"));
			Button link = chip.Q<Button>("status-chip-link");
			Assert.That(link, Is.Not.Null);
			Assert.That(link.tooltip, Is.EqualTo("Open the QA queue."));
			Submit(link);
			Assert.That(linkCalls, Is.EqualTo(1));
		}

		[UnityTest]
		public IEnumerator TeamRosterStatusUsesAnIconAndLocalizedText()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Build(FurnitureKind.Desk, 4, 3, 0), Is.True);
			Assert.That(simulation.Hire(3), Is.True);
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "5,520 cr");
			Submit(root.Q<Button>("tab-team"));
			yield return WaitUntil(() => root.Q("employee-3")?.Q<OfficeStatusChip>("staff-status") != null);

			OfficeStatusChip status = root.Q("employee-3").Q<OfficeStatusChip>("staff-status");
			Assert.That(status.Q("status-chip-icon"), Is.Not.Null);
			Assert.That(status.Q<Label>("status-chip-text").text, Is.Not.Empty);
		}

		[UnityTest]
		public IEnumerator HudShowsTheUnpaidExpenseDebtAmount()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			state.Finance.OpeningCash = 100;
			state.Finance.Cash = 100;
			new CompanySimulation(state).Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Debt, Is.EqualTo(850));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);

			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("debt").text.Contains("850") &&
				!root.Q("statDebt").ClassListContains("stat-hidden"));

			Assert.That(root.Q<Label>("debt").text, Does.Contain("850"));
		}

		[UnityTest]
		public IEnumerator ActiveOrderCardsShowTheStageStepsAndGrowTheProgressMeter()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr");

			Submit(root.Q<Button>("qa"));
			yield return WaitUntil(() => root.Q<Label>("budget").text == "5,550 cr");

			Submit(root.Q("order-1").Q<Button>("accept"));
			yield return WaitUntil(() => root.Q("order-1").Q<Button>("priority") != null);

			VisualElement card = root.Q("order-1");
			Assert.That(card.Query(className: "step").ToList().Count, Is.EqualTo(4));
			Assert.That(card.Q(className: "step-current").Q<Label>().text, Is.EqualTo("Research"));
			Assert.That(card.Q(className: "meter-fill"), Is.Not.Null);
		}

		[UnityTest]
		public IEnumerator TutorialObservesOfficeActionsResumesAndCanBeSkipped()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(
				() => root.Q<Label>("tutorialTitle").text == "Your first release",
				"A new office should start on the first-release tutorial step."
			);

			GameObject employee = GameObject.Find("Employee 1");
			Transform model = employee.transform.Find("Character model");
			Assert.That(model, Is.Not.Null);
			Assert.That(model.GetComponentInChildren<SkinnedMeshRenderer>(), Is.Not.Null);

			Submit(root.Q<Button>("tutorialAction"));
			Assert.That(root.Q<Label>("tutorialTitle").text, Is.EqualTo("Set up quality assurance"));
			Assert.That(root.Q<Button>("qa").ClassListContains("tutorial-focus"));
			Submit(root.Q<Button>("qa"));
			yield return WaitUntil(
				() => root.Q<Label>("tutorialTitle").text == "Accept a contract",
				"Completing the QA action should advance to the contract tutorial step."
			);

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

			root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(
				() => root.Q<Label>("tutorialTitle").text == "Accept a contract",
				"The active tutorial step should resume after the office reloads."
			);

			Submit(root.Q("order-1").Q<Button>("accept"));
			yield return WaitUntil(
				() => root.Q<Label>("tutorialTitle").text == "Follow the work",
				"Accepting a contract should advance to the follow-the-work tutorial step."
			);

			Submit(root.Q<Button>("tutorialSkip"));
			Assert.That(root.Q("tutorialCard").style.display.value, Is.EqualTo(DisplayStyle.None));
			Submit(root.Q<Button>("tutorialHelp"));
			Assert.That(root.Q<Button>("tutorialAction").text, Is.EqualTo("Next"));
		}

		[UnityTest]
		public IEnumerator ReturnReportSurvivesLanguageChangeAndOpensBuildForMissingQa()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 360;
			CompanyState state = CompanySimulation.Create(utc, 42);
			Assert.That(new CompanySimulation(state).Accept(1, rush: false), Is.True);
			string profilePath = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(profilePath);
			File.WriteAllText(Path.Combine(profilePath, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			Label summary = root.Q<Label>("reportSummary");
			Button next = root.Q<Button>("reportNext");
			yield return WaitUntil(() => next.text == "Open Build");

			Assert.That(summary.text, Does.Contain("Waiting for a QA stand"));
			Button queue = root.Q<Button>("officeQaQueue");
			Assert.That(queue.text, Is.EqualTo("QA stand needed · 1 waiting"));
			Assert.That(queue.style.display.value, Is.EqualTo(DisplayStyle.Flex));
			Assert.That(root.Q("order-1").Q<Button>("resolve-block").text, Is.EqualTo("Open Build"));
			long receipts = ReadProfile().Finance.Receipts;

			Submit(root.Q<Button>("language"));
			yield return WaitUntil(() => next.text == "Открыть стройку");
			Assert.That(summary.text, Does.Contain("Требуется стенд QA"));

			Submit(next);
			Assert.That(root.Q<Button>("tab-build").ClassListContains("tab-selected"), Is.True);
			Assert.That(root.Q("offlineReport").style.display.value, Is.EqualTo(DisplayStyle.None));
			Assert.That(ReadProfile().Finance.Receipts, Is.EqualTo(receipts));

			Submit(root.Q<Button>("tab-orders"));
			Submit(queue);
			Assert.That(root.Q<Button>("tab-build").ClassListContains("tab-selected"), Is.True);
		}

		[UnityTest]
		public IEnumerator ReducedMotionPersistsWhenTheOfficeReopens()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr" && root.Q("deskPanel").enabledInHierarchy);

			Submit(root.Q<Button>("settings"));
			Assert.That(root.Q("deskPanel").ClassListContains("desk-settings-open"), Is.True);
			root.Q<Toggle>("reduceMotion").value = true;
			Assert.That(root.ClassListContains("reduce-motion"), Is.True);

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr" && root.Q("deskPanel").enabledInHierarchy);
			Assert.That(root.Q<Toggle>("reduceMotion").value, Is.True);
			Assert.That(root.ClassListContains("reduce-motion"), Is.True);
		}

		[UnityTest]
		public IEnumerator OfficeMarkersShowTheCurrentTaskAndOpenTheEmployeeCard()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			Assert.That(new CompanySimulation(state).Accept(1), Is.True);
			string folder = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(folder);
			File.WriteAllText(Path.Combine(folder, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(
				() => root.Q<Button>("office-employee-1")?.text == "Research",
				() => $"Expected employee marker label Research, got '{root.Q<Button>("office-employee-1")?.text ?? "<missing>"}'."
			);
			Button marker = root.Q<Button>("office-employee-1");
			yield return WaitUntil(
				() => marker.worldBound.width > 0,
				() => $"Expected employee marker to be visible, got bounds {marker.worldBound}."
			);
			AssertFits(root.Q("officeEmployees"), marker);
			Assert.That(marker.tooltip, Does.Contain("Mira Bell"));
			Assert.That(root.Q<Button>("office-employee-2").text, Is.EqualTo("Available"));

			Submit(marker);
			Assert.That(root.Q<Button>("tab-team").ClassListContains("tab-selected"), Is.True);
			Assert.That(root.Q("employee-1"), Is.Not.Null);

			Submit(root.Q<Button>("language"));
			yield return WaitUntil(
				() => marker.text == "Исследует",
				() => $"Expected Russian task label, got '{marker.text}'."
			);
		}

		[UnityTest]
		public IEnumerator OperationsConfirmCompanyClosureAndPersistRescueOffer()
		{
			long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyState state = CompanySimulation.Create(utc, 42);
			state.Employees.Clear();
			FinanceSystem.Initialize(state.Finance, 0);
			string folder = Path.Combine(Application.persistentDataPath, _profile);
			Directory.CreateDirectory(folder);
			File.WriteAllText(Path.Combine(folder, "company.json"), JsonUtility.ToJson(state));

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "0 cr");
			Assert.That(ReadProfile().Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.True);

			Submit(root.Q<Button>("tab-operations"));
			yield return WaitUntil(() => root.Q<Button>("close-company") != null);
			Submit(root.Q<Button>("close-company"));
			yield return WaitUntil(() => root.Q<Button>("confirm-close-company") != null);
			Submit(root.Q<Button>("confirm-close-company"));
			yield return WaitUntil(() => root.Query<Label>().ToList().Any(label =>
				label.text == "The studio is closed. Simulation and company actions have stopped."));

			Assert.That(ReadProfile().IsBankrupt, Is.True);
		}

		[UnityTest]
		public IEnumerator SettingsSaveImmediatelyAndRequireConfirmationToResetProgress()
		{
			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr" && root.Q<Button>("qa").enabledInHierarchy);
			Submit(root.Q<Button>("qa"));
			yield return WaitUntil(() => root.Q<Label>("budget").text == "5,550 cr");

			Submit(root.Q<Button>("settings"));
			SliderInt volume = root.Q<SliderInt>("officeVolume");
			Assert.That(volume.value, Is.EqualTo(70));
			AudioSource room = UnityEngine.Object.FindObjectsByType<AudioSource>()
				.Single(source => source.loop && source.clip != null && source.clip.name == "RoomTone");
			Assert.That(room.volume, Is.EqualTo(0.7f).Within(0.01f));
			volume.value = 0;
			Assert.That(room.volume, Is.Zero);
			root.Q<Toggle>("reduceMotion").value = true;
			Submit(root.Q<Button>("saveNow"));
			yield return WaitUntil(() => root.Q<Label>("saveSettingsStatus").text == "Company saved.");

			Submit(root.Q<Button>("askResetSave"));
			Assert.That(root.Q("resetSaveConfirm").ClassListContains("is-open"), Is.True);
			Submit(root.Q<Button>("cancelResetSave"));
			Assert.That(root.Q("resetSaveConfirm").ClassListContains("is-open"), Is.False);
			Assert.That(ReadProfile().Finance.Cash, Is.EqualTo(5550));

			Submit(root.Q<Button>("askResetSave"));
			Submit(root.Q<Button>("confirmResetSave"));
			yield return WaitUntil(() => root.Q<Label>("saveSettingsStatus").text == "New company started.");
			Assert.That(ReadProfile().Finance.Cash, Is.EqualTo(6000));
			Assert.That(ReadProfile().HasQaStand, Is.False);
			Assert.That(root.Q("tutorialCard").style.display.value, Is.EqualTo(DisplayStyle.Flex));
			Assert.That(volume.value, Is.Zero);
			Assert.That(root.Q<Toggle>("reduceMotion").value, Is.True);

			yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
			root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			yield return WaitUntil(() => root.Q<Label>("budget").text == "6,000 cr");
			Assert.That(root.Q<SliderInt>("officeVolume").value, Is.Zero);
		}

		private CompanyState ReadProfile()
		{
			string path = Path.Combine(Application.persistentDataPath, _profile, "company.json");
			using FileStream snapshot = new(
				path,
				FileMode.Open,
				FileAccess.Read,
				FileShare.ReadWrite | FileShare.Delete
			);
			using StreamReader reader = new(snapshot);
			return JsonUtility.FromJson<CompanyState>(reader.ReadToEnd());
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

		private static void SendKey(Button button, KeyCode keyCode)
		{
			Event systemEvent = new() { type = EventType.KeyDown, keyCode = keyCode };
			using KeyDownEvent keyDown = KeyDownEvent.GetPooled(systemEvent);
			keyDown.target = button;
			button.SendEvent(keyDown);
		}

		private static void SendNavigation(Button button, NavigationMoveEvent.Direction direction)
		{
			using NavigationMoveEvent navigation = NavigationMoveEvent.GetPooled(direction, EventModifiers.None);
			navigation.target = button;
			button.SendEvent(navigation);
		}

		private static IEnumerator WaitUntil(Func<bool> ready, string failureMessage = null)
		{
			double deadline = Time.realtimeSinceStartupAsDouble + 10;
			while (!ready() && Time.realtimeSinceStartupAsDouble < deadline)
				yield return null;

			Assert.That(
				ready(),
				Is.True,
				failureMessage ?? "The office panel did not reach the expected state."
			);
		}

		private static IEnumerator WaitUntil(Func<bool> ready, Func<string> failureMessage)
		{
			double deadline = Time.realtimeSinceStartupAsDouble + 10;
			while (!ready() && Time.realtimeSinceStartupAsDouble < deadline)
				yield return null;

			Assert.That(ready(), Is.True, failureMessage());
		}
	}
}
#endif