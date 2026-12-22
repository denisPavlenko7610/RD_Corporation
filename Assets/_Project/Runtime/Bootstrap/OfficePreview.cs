using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using RD.Foundation;
using RD.Localization;
using RD.Settings;
using RD.Tutorials;
using RD.Timers;
using UnityEngine;
using UnityEngine.UIElements;
using Application = UnityEngine.Application;

namespace RD.Corporation
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class OfficePreview : MonoBehaviour
	{
		[SerializeField] private TextAsset _strings;
		[SerializeField] private GameObject _qaStand;
		[SerializeField] private string _profileFolder = SteamBuildProfile.LegacyV08ProfileFolder;
		private OfficeLayoutView _layout;
		private OfficeEmployeeMarkers _employeeMarkers;
		private OfficeAudio _audio;
		private readonly HashSet<int> _heardReleases = new();
		private OfficePanels _panels;
		private OfficeOrderBoard _board;
		private OfficeTutorial _tutorial;
		private OfficeProjectCard _projectCard;
		private OfficeTimeControls _time;
		private OfficeGameWizard _wizard;
		private OfficeProjectList _projectList;
		private CompanySession _session;
		private ILocalizationService _text;
		private ISettingsService _settings;
		private readonly SettingKey<string> _language = SettingKey.String("language", "en", value => value == "ru" ? "ru" : "en");
		private readonly SettingKey<bool> _reduceMotion = SettingKey.Bool("reduceMotion", false);
		private readonly SettingKey<int> _volume = SettingKey.Int("officeVolume", 70, value => Mathf.Clamp(value, 0, 100));
		private IClock _clock;
		private VisualElement _root;
		private PanelSettings _panelSettings;
		private float _previousPanelScale;
		private double _nextRefresh;
		private double _nextSave;
		private double _lastSimulationFrameTime;
		private bool _paused;
		private bool _applicationFocused = true;
		private bool _applicationSuspended;
		private bool _busy;
		private bool _activeTimeOnly;
		private bool _quitSaveInProgress;
		private bool _allowQuitAfterSave;
		private bool _quitSaveFailed;
		private CompanyAdvanceSnapshot _returnReport;
		private CompanyQuerySnapshot _returnSnapshot;
		private bool _recoveredSave;
		private string _reportTab;
		private int _reportOrderId;
		private int _qaWaitingOrder;
		private bool _qaMissing;
		private string _saveSettingsStatus;
		private long _lastCash = -1;
		private long _renderedRevision = -1;
		private (long Receipts, long Payments) _ledgerVersion = (-1, -1);

		private async void Start()
		{
			_clock = UnityClocks.RealtimeSinceStartup;
			_lastSimulationFrameTime = _clock.Now;
			CompanyAdvanceSnapshot initialReport = null;
			string settingsPrefix = "rd.corporation." + _profileFolder + ".";
			string tutorialPrefix = settingsPrefix + "tutorial.";
			SteamSessionConsumer consumer = FindAnyObjectByType<SteamSessionConsumer>();
			if (consumer != null && consumer.TryTakeSession(
				out CompanySession steamSession,
				out CompanyAdvanceSnapshot steamReport,
				out string steamSettingsPrefix
			))
			{
				_session = steamSession;
				_activeTimeOnly = true;
				initialReport = steamReport;
				settingsPrefix = steamSettingsPrefix;
				tutorialPrefix = settingsPrefix + "tutorial.";
				_applicationFocused = Application.isFocused;
				UpdateSimulationFocusPause();
			}
			else
			{
				Func<long> utcNow = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
				CompanySave save = new(Path.Combine(Application.persistentDataPath, _profileFolder));
				SimulationTimeConfig timeConfig = SimulationTimeConfig.Load();
				_session = new CompanySession(
					save,
					utcNow,
					timeConfig.Balance,
					useSimulationRunner: false,
					OfficeGridDefinition.LegacyAndroid
				);
			}

			_session.SnapshotChanged += RenderSnapshot;
			_settings = new SettingsService(new PlayerPrefsKeyValueStore(settingsPrefix));
			TextAsset russian = Resources.Load<TextAsset>("OfficePreview.ru");
			_text = new LocalizationService(new PreviewLocalization(
				_strings.text,
				russian?.text,
				_settings.Get(_language)
			));

			UIDocument document = GetComponent<UIDocument>();
			_panelSettings = document.panelSettings;
			_previousPanelScale = _panelSettings.scale;
			_root = document.rootVisualElement;
			_session.SaveStatusChanged += OnSaveStatusChanged;
			OfficeUi.DecorateButtons(_root);
			_root.RegisterCallback<GeometryChangedEvent>(OnPanelGeometryChanged);
			UpdateUiScale();
			RenderSaveStatus(_session.SaveStatus);
			ApplyLanguage();
			_root.Q<Button>("settings").clicked += () =>
				SetSettingsOpen(!_root.Q("deskPanel").ClassListContains("desk-settings-open"));
			_root.Q<Button>("saveNow").clicked += () => ManageSave(reset: false);
			_root.Q<Button>("askResetSave").clicked += () =>
			{
				SetSaveSettingsStatus(null);
				SetResetConfirmation(true);
			};
			_root.Q<Button>("cancelResetSave").clicked += () => SetResetConfirmation(false);
			_root.Q<Button>("confirmResetSave").clicked += () => ManageSave(reset: true);

			Toggle reduceMotion = _root.Q<Toggle>("reduceMotion");
			reduceMotion.SetValueWithoutNotify(_settings.Get(_reduceMotion));
			ApplyMotionPreference(reduceMotion.value);
			reduceMotion.RegisterValueChangedCallback(change =>
			{
				_settings.Set(_reduceMotion, change.newValue);
				_settings.Flush();
				ApplyMotionPreference(change.newValue);
			});

			SliderInt volume = _root.Q<SliderInt>("officeVolume");
			volume.SetValueWithoutNotify(_settings.Get(_volume));
			volume.RegisterValueChangedCallback(change =>
			{
				_settings.Set(_volume, change.newValue);
				_settings.Flush();
				_audio?.SetVolume(change.newValue);
			});
			_root.RegisterCallback<ClickEvent>(evt => PlayButtonClick(evt.target), TrickleDown.TrickleDown);
			_root.RegisterCallback<NavigationSubmitEvent>(evt => PlayButtonClick(evt.target), TrickleDown.TrickleDown);

			Button language = _root.Q<Button>("language");
			language.clicked += ChangeLanguage;
			language.SetEnabled(_text.AvailableLocales.Count > 1);
			Button reportAction = _root.Q<Button>("reportAction");
			reportAction.style.display = DisplayStyle.None;
			reportAction.clicked += () => _panels.OpenOperations();
			_root.Q<Button>("reportNext").clicked += OpenReportDestination;
			_root.Q<Button>("officeQaQueue").clicked += () =>
			{
				if (_busy || _paused || _qaWaitingOrder == 0)
				{
					return;
				}

				if (_qaMissing)
				{
					_panels.SelectTab("build");
				}
				else
				{
					OpenOrder(_qaWaitingOrder);
				}
			};
			_root.Q<Button>("reportDismiss").clicked += () =>
			{
				DismissReport();
				Refresh();
			};
			Button qa = _root.Q<Button>("qa");
			qa.text = _text.Get("qaBuy");
			qa.clicked += () => Execute(new BuyQaStandCommand());
			SetDeskEnabled(false);
			SetStatus(_text.Get("loading"));

			try
			{
				_layout = new OfficeLayoutView(_qaStand);
				_panels = new OfficePanels(
					_root,
					_text,
					_layout,
					Execute,
					(kind, x, z, rotation, moveId) => _session.PreviewFurniturePlacement(kind, x, z, rotation, moveId)
				);
				_panels.TabSelected += () => SetSettingsOpen(false);
				_board = new OfficeOrderBoard(
					_root,
					_text,
					Execute,
					(orderId, reuse) => _session.Forecast(orderId, reuse),
					Refresh,
					_panels.SelectTab
				);
				_root.Q<Button>("districtBadge").clicked += _panels.OpenCity;
				_projectCard = new OfficeProjectCard(_root, _text, OpenOrder);
				_time = new OfficeTimeControls(_root, _text, _session, SimulationTimeConfig.Load().Balance,
					SteamBuildProfile.Active.MaximumEraCount);
				_wizard = new OfficeGameWizard(_root, _text, SimulationTimeConfig.Load().Balance, _session.ForecastProject,
					CreateProject, open =>
					{
						if (open)
						{
							SetSettingsOpen(false);
						}
						_time.SetMenuOpen(open);
					});
				_projectList = new OfficeProjectList(_root, _text, Execute, _wizard.Open);
				if (Camera.main != null)
				{
					OfficeCameraControls camera = new(
						Camera.main,
						_root,
						_text.Get("cameraZoomIn"),
						_text.Get("cameraZoomOut"),
						_text.Get("cameraReset")
					);
					camera.CellPicked += _panels.ChooseCell;
					_employeeMarkers = new OfficeEmployeeMarkers(_root, Camera.main, _layout, _text, OpenEmployee);
				}

				CompanyAdvanceSnapshot report = initialReport ?? await _session.OpenAsync(destroyCancellationToken);
				Application.wantsToQuit += WantsToQuit;
				CompanyQuerySnapshot snapshot = _session.QuerySnapshot;
				SetStatus(string.Empty);
				_audio = new OfficeAudio(transform, _settings.Get(_volume));
				_audio.SetPaused(_paused);
				foreach (CompanyOrderSnapshot order in snapshot.Orders.Where(order => order.Stage == OrderStage.Released))
					_heardReleases.Add(order.Id);
				ShowReport(report, _session.Recovered, snapshot);
				TutorialService tutorialService = new(
					new PlayerPrefsTutorialProgressStore(tutorialPrefix)
				);
				_tutorial = new OfficeTutorial(_root, _panels, _text, tutorialService);
				_tutorial.Start(snapshot);
				SetDeskEnabled(true);
				_lastSimulationFrameTime = _clock.Now;
				_nextSave = _clock.Now + 1;
				Refresh();
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				SetStatus(_text.Get("loadFailed"));
				Debug.LogException(exception, this);
			}
		}

		private void Update()
		{
			if (_session?.Ready == true && !_paused && !_busy)
			{
				_time?.ReadHotkeys(_wizard.IsOpen || _root.Q("deskPanel").ClassListContains("desk-settings-open"));
			}

			double now = _clock.Now;
			if (_activeTimeOnly && _session?.Ready == true)
			{
				double elapsed = Math.Max(0, now - _lastSimulationFrameTime);
				_lastSimulationFrameTime = now;
				_session.AdvanceFrame(TimeSpan.FromSeconds(elapsed));
			}

			if (_paused || _busy || _session?.Ready != true || now < _nextRefresh)
			{
				return;
			}

			_nextRefresh = now + 1;
			if (now >= _nextSave)
			{
				Checkpoint(offline: false, showReport: false);
			}
			else
			{
				_ = _session.QuerySnapshot;
			}
		}

		private void OnApplicationFocus(bool focused)
		{
			_applicationFocused = focused;
			if (_clock != null)
			{
				_lastSimulationFrameTime = _clock.Now;
			}

			UpdateSimulationFocusPause();
		}

		private void OnApplicationPause(bool paused)
		{
			_applicationSuspended = paused;
			if (_clock != null)
			{
				_lastSimulationFrameTime = _clock.Now;
			}

			UpdateSimulationFocusPause();
			if (_paused == paused)
			{
				return;
			}

			_paused = paused;
			_audio?.SetPaused(paused);
			if (_session?.Ready == true)
			{
				if (paused)
				{
					SaveBeforeSuspend();
				}
				else if (_activeTimeOnly)
				{
					ResumeActiveSession();
				}
				else
				{
					Checkpoint(offline: true, showReport: true);
				}
			}
		}

		private void UpdateSimulationFocusPause()
		{
			if (_activeTimeOnly && _session?.UsesSimulationRunner == true)
			{
				_session.SetPauseReason(SimulationPauseReason.Focus, _applicationSuspended || !_applicationFocused);
			}
		}

		private bool WantsToQuit()
		{
			if (_allowQuitAfterSave || _session?.Ready != true)
			{
				return true;
			}

			if (_quitSaveFailed)
			{
				_quitSaveFailed = false;
				return true;
			}

			if (_quitSaveInProgress)
			{
				return false;
			}

			_quitSaveInProgress = true;
			SaveBeforeQuit();
			return false;
		}

		private async void SaveBeforeSuspend()
		{
			try
			{
				await _session.SaveNowAsync(CancellationToken.None);
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				SetStatus(_text.Get("saveFailed"));
				Debug.LogException(exception, this);
			}
		}

		private async void ResumeActiveSession()
		{
			try
			{
				await _session.ResumeAsync(CancellationToken.None);
				Refresh();
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				SetStatus(_text.Get("saveFailed"));
				Debug.LogException(exception, this);
			}
		}

		private async void SaveBeforeQuit()
		{
			try
			{
				await _session.SaveNowAsync(CancellationToken.None);
				_allowQuitAfterSave = true;
				Application.Quit();
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				_quitSaveInProgress = false;
				_quitSaveFailed = true;
				SetStatus(_text.Get("saveFailed"));
				Debug.LogException(exception, this);
			}
		}

		private async void Checkpoint(bool offline, bool showReport)
		{
			_nextSave = _clock.Now + 1;
			try
			{
				CompanyAdvanceSnapshot report = await _session.CheckpointAsync(offline, destroyCancellationToken);
				if (showReport)
				{
					_heardReleases.UnionWith(report.Released);
					ShowReport(report, false);
				}
				if (!_paused && !_busy)
				{
					Refresh();
				}
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				SetStatus(_text.Get("saveFailed"));
				Debug.LogException(exception, this);
			}
		}

		private void Execute(CompanyCommand command) => Execute(command, null);

		private void CreateProject(CreateProjectCommand command) => Execute(command, _wizard.Complete);

		private async void Execute(CompanyCommand command, Action<CommandResult> completed)
		{
			if (_busy || _paused || _session?.Ready != true)
			{
				return;
			}

			_busy = true;
			SetDeskEnabled(false);
			try
			{
				CommandResult result = await _session.ExecuteAsync(command, destroyCancellationToken);
				_board.ResetCancellation();
				SetStatus(result.Succeeded ? string.Empty : _text.Get("rejected"));
				completed?.Invoke(result);
				if (result.Succeeded)
				{
					_audio?.Confirm();
				}
				_nextSave = _clock.Now + 1;
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				SetStatus(_text.Get("saveFailed"));
				Debug.LogException(exception, this);
			}
			finally
			{
				_busy = false;
				if (this != null)
				{
					SetDeskEnabled(true);
					Refresh();
				}
			}
		}

		private async void ManageSave(bool reset)
		{
			if (_busy || _paused || _session?.Ready != true)
			{
				return;
			}

			_busy = true;
			SetDeskEnabled(false);
			SetSaveSettingsStatus(reset ? "resetSaveWorking" : "saveNowWorking");
			try
			{
				if (reset)
				{
					await _session.ResetAsync(destroyCancellationToken);
					DismissReport();
					_panels.ResetCompanyView();
					SetSettingsOpen(true);
					_board.ResetCancellation();
					_board.Invalidate();
					_heardReleases.Clear();
					_lastCash = -1;
					_ledgerVersion = (-1, -1);
					_tutorial.RestartForNewCompany(_session.QuerySnapshot);
					_wizard.Discard();
					SetStatus(string.Empty);
				}
				else
				{
					await _session.SaveNowAsync(destroyCancellationToken);
				}

				_nextSave = _clock.Now + 1;
				SetSaveSettingsStatus(reset ? "resetSaveDone" : "saveNowDone");
				_audio?.Confirm();
			}
			catch (OperationCanceledException) when (this == null) { }
			catch (Exception exception)
			{
				SetSaveSettingsStatus(reset ? "resetSaveFailed" : "saveNowFailed");
				Debug.LogException(exception, this);
			}
			finally
			{
				_busy = false;
				if (this != null)
				{
					SetResetConfirmation(false);
					SetDeskEnabled(true);
					Refresh();
				}
			}
		}

		private void SetSettingsOpen(bool open)
		{
			VisualElement desk = _root.Q("deskPanel");
			if (desk.ClassListContains("desk-settings-open") == open)
			{
				return;
			}

			SetResetConfirmation(false);
			desk.EnableInClassList("desk-settings-open", open);
			_time?.SetMenuOpen(open);
			_root.Q<Button>("settings").text = _text.Get(open ? "settingsDone" : "settings");
			if (open)
			{
				_root.Q<ScrollView>("settingsPanel").scrollOffset = Vector2.zero;
			}
		}

		private void SetResetConfirmation(bool shown)
		{
			VisualElement confirmation = _root.Q("resetSaveConfirm");
			confirmation.EnableInClassList("is-open", shown);
			_root.Q<Button>("askResetSave").SetEnabled(!shown);
			_root.Q<Button>("saveNow").SetEnabled(!shown);
			if (shown)
			{
				confirmation.schedule.Execute(() =>
				{
					if (confirmation.ClassListContains("is-open"))
					{
						_root.Q<ScrollView>("settingsPanel").ScrollTo(confirmation);
					}
				});
			}
		}

		private void SetSaveSettingsStatus(string key)
		{
			_saveSettingsStatus = key;
			Label label = _root.Q<Label>("saveSettingsStatus");
			label.text = key == null ? string.Empty : _text.Get(key);
			label.style.display = key == null ? DisplayStyle.None : DisplayStyle.Flex;
		}

		private void Refresh()
		{
			CompanyQuerySnapshot snapshot = _session.QuerySnapshot;
			if (snapshot != null)
			{
				RenderSnapshot(snapshot, force: true);
			}
		}

		private void RenderSnapshot(CompanyQuerySnapshot snapshot) => RenderSnapshot(snapshot, force: false);

		private void RenderSnapshot(CompanyQuerySnapshot snapshot, bool force)
		{
			if (snapshot == null || (!force && snapshot.Revision == _renderedRevision))
			{
				return;
			}

			_renderedRevision = snapshot.Revision;
			CompanyAdvanceSnapshot report = snapshot.Report;
			bool released = false;
			foreach (CompanyOrderSnapshot order in snapshot.Orders)
			{
				if (order.Stage == OrderStage.Released)
				{
					released |= _heardReleases.Add(order.Id);
				}
			}
			if (released && !_paused)
			{
				_audio?.Release();
			}

			ShowStats(snapshot, report);
			Button qa = _root.Q<Button>("qa");
			qa.text = _text.Get(snapshot.HasQaStand ? "qaReady" : "qaBuy");
			qa.EnableInClassList("qa-done", snapshot.HasQaStand);
			qa.SetEnabled(
				!snapshot.HasQaStand && snapshot.QaStandPlacement == PlacementIssue.Valid
			);
			_layout.Render(snapshot, report);
			ApplyBackdrop(_layout.Backdrop);
			_employeeMarkers?.Render(snapshot, report);
			_panels.Render(snapshot, report);
			UpdateReportDestination(snapshot, report);
			UpdateOfficeQaQueue(snapshot, report);

			_root.Q<Button>("districtBadge").text = _text.Get("boardDistrict", _text.Get("district-" + snapshot.SelectedDistrict));
			_board.Render(snapshot, report);
			_projectCard.Render(snapshot, report);
			_projectList.Render(snapshot);
			_wizard.Render(snapshot);
			_time.Render(snapshot.GameSeconds);
			_tutorial?.Observe(snapshot);
			if (_ledgerVersion == (snapshot.Receipts, snapshot.Payments))
			{
				return;
			}

			_ledgerVersion = (snapshot.Receipts, snapshot.Payments);
			VisualElement ledger = _root.Q("ledger");
			ledger.Clear();
			_root.Q("activity").style.display = snapshot.Ledger.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			foreach (CompanyLedgerSnapshot entry in snapshot.Ledger.Reverse().Take(4))
			{
				VisualElement row = OfficeUi.Row("ledger-row");
				row.Add(OfficeUi.Text(_text.Get(entry.Reason.ToString()), "ledger-reason"));
				Label amount = OfficeUi.Text(_text.Get("ledgerAmount", entry.Amount), "ledger-amount");
				amount.EnableInClassList("amount-up", entry.Amount > 0);
				amount.EnableInClassList("amount-down", entry.Amount < 0);
				row.Add(amount);
				ledger.Add(row);
			}
		}

		private void ShowStats(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			_root.Q<Label>("budget").text = _text.Get("budget", state.Cash);
			_root.Q<Label>("reputation").text = state.Reputation.ToString();
			_root.Q<Label>("debt").text = _text.Get("priceChip", state.Debt);
			_root.Q<Label>("staff").text = $"{report.FreeWorkers}/{state.Employees.Count}";
			_root.Q("statDebt").EnableInClassList("stat-hidden", state.Debt <= 0);
			if (!_root.ClassListContains("reduce-motion") && _lastCash >= 0 && state.Cash != _lastCash)
			{
				OfficeUi.Pulse(_root.Q("statCash"), state.Cash > _lastCash ? "stat-gain" : "stat-loss", 700);
			}

			_lastCash = state.Cash;
		}

		private void ShowReport(CompanyAdvanceSnapshot report, bool recovered, CompanyQuerySnapshot snapshot = null)
		{
			if (!recovered && !report.ClockRolledBack && report.Seconds < 60 && report.Released.Count == 0)
			{
				return;
			}

			_returnReport = report;
			_returnSnapshot = snapshot ?? _session.QuerySnapshot;
			_recoveredSave = recovered;
			RenderReturnReport();
			_root.Q<ScrollView>("officeInbox").scrollOffset = Vector2.zero;
		}

		private void RenderReturnReport()
		{
			if (_returnReport == null)
			{
				return;
			}

			CompanyAdvanceSnapshot report = _returnReport;
			CompanyQuerySnapshot state = _returnSnapshot;
			List<string> lines = new();
			if (_recoveredSave)
			{
				lines.Add(_text.Get("recovered"));
			}

			if (report.ClockRolledBack)
			{
				lines.Add(_text.Get("rollback"));
			}

			if (report.Seconds > 0)
			{
				lines.Add(_text.Get("offline", report.Seconds / 60, report.Seconds % 60, report.Income, report.Spending));
				lines.Add(_text.Get("reportWorkers", report.FreeWorkers, state.Employees.Count));
				if (report.WaitingSupport > 0)
				{
					lines.Add(_text.Get("offlineSupport", report.WaitingSupport));
				}
			}

			string[] releases = state.Orders.Where(order => report.Released.Contains(order.Id))
				.Select(order => _text.Get(OrderCatalog.Get(order.TemplateId).ClientKey)).ToArray();
			if (releases.Length > 0)
			{
				lines.Add(_text.Get("offlineReleased", string.Join(", ", releases)));
			}

			foreach (OrderBlock block in report.Blocked.Where(item => item.Reason != BlockReason.None))
			{
				CompanyOrderSnapshot order = state.Orders.FirstOrDefault(item => item.Id == block.OrderId);
				if (order.Id != 0)
				{
					lines.Add(_text.Get("reportBlock", _text.Get(OrderCatalog.Get(order.TemplateId).ClientKey),
						_text.Get(OfficeUi.BlockReasonKey(block.Reason))));
				}
			}

			if (report.SkippedSeconds > 0)
			{
				lines.Add(_text.Get("cap"));
			}

			_root.Q<Label>("reportTitle").text = _text.Get("reportTitle");
			_root.Q<Label>("reportSummary").text = string.Join("\n", lines);
			_root.Q<Button>("reportDismiss").text = _text.Get("reportDismiss");
			_root.Q("offlineReport").style.display = DisplayStyle.Flex;
		}

		private void UpdateReportDestination(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			Button inboxAction = _root.Q<Button>("reportAction");
			bool hasOperations = state.Notice != null || report.WaitingSupport > 0;
			inboxAction.style.display = _returnReport == null && hasOperations ? DisplayStyle.Flex : DisplayStyle.None;
			if (hasOperations)
			{
				inboxAction.text = _text.Get(state.Notice != null ? "openEvent" : "openSupport", report.WaitingSupport);
			}

			if (_returnReport == null)
			{
				return;
			}

			OrderBlock blocker = report.Blocked.Where(item =>
					item.Reason is BlockReason.QaStand or BlockReason.NoWorker or BlockReason.NoDesk or BlockReason.Rework)
				.OrderByDescending(item => state.Orders.First(order => order.Id == item.OrderId).Priority)
				.ThenBy(item => state.Orders.First(order => order.Id == item.OrderId).DueAt)
				.ThenBy(item => item.OrderId).FirstOrDefault();
			(string tab, string caption) = blocker.Reason switch
			{
				BlockReason.QaStand => ("build", _text.Get("openBuild")),
				BlockReason.NoWorker or BlockReason.NoDesk => ("team", _text.Get("openTeam")),
				BlockReason.Rework => ("orders", _text.Get("reportOpenOrder")),
				_ when hasOperations => ("operations", inboxAction.text),
				_ => (null, string.Empty)
			};
			_reportTab = tab;
			_reportOrderId = blocker.OrderId;
			Button next = _root.Q<Button>("reportNext");
			next.text = caption;
			next.style.display = _reportTab == null ? DisplayStyle.None : DisplayStyle.Flex;
		}

		private void UpdateOfficeQaQueue(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			CompanyOrderSnapshot[] waiting = report.Blocked.Where(block => block.Reason != BlockReason.None)
				.Select(block => state.Orders.FirstOrDefault(order => order.Id == block.OrderId))
				.Where(order => order.Stage == OrderStage.Verification)
				.OrderByDescending(order => order.Priority)
				.ThenBy(order => order.DueAt)
				.ThenBy(order => order.Id).ToArray();

			Button queue = _root.Q<Button>("officeQaQueue");
			_qaWaitingOrder = waiting.Length == 0 ? 0 : waiting[0].Id;
			_qaMissing = !state.HasQaStand;
			queue.style.display = waiting.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
			if (waiting.Length > 0)
			{
				queue.text = _text.Get(_qaMissing ? "officeQaMissing" : "officeQaWaiting", waiting.Length);
			}
		}

		private void OpenReportDestination()
		{
			if (_reportTab == null || _paused || _busy)
			{
				return;
			}

			if (_reportTab == "orders")
			{
				OpenOrder(_reportOrderId);
			}
			else
			{
				_panels.SelectTab(_reportTab);
			}

			DismissReport();
			Refresh();
		}

		private void LateUpdate() => _employeeMarkers?.UpdatePositions();

		private void OpenEmployee(int id)
		{
			if (!_busy && !_paused)
			{
				OpenPanelItem("team", "team", "employee-" + id);
			}
		}

		private void OpenOrder(int id) => OpenPanelItem("orders", "ordersPane", "order-" + id);

		private void OpenPanelItem(string tab, string paneName, string cardName)
		{
			_panels.SelectTab(tab);
			ScrollView pane = _root.Q<ScrollView>(paneName);
			pane.schedule.Execute(() =>
			{
				VisualElement card = pane.Q(cardName);
				if (card != null)
				{
					pane.ScrollTo(card);
				}
			});
		}

		private void DismissReport()
		{
			_returnReport = null;
			_returnSnapshot = null;
			_reportTab = null;
			_root.Q("offlineReport").style.display = DisplayStyle.None;
		}

		private async void ChangeLanguage()
		{
			string target = _text.CurrentLocale == "ru" ? "en" : "ru";
			try
			{
				await _text.SetLocaleAsync(target, destroyCancellationToken);
				_settings.Set(_language, target);
				_settings.Flush();
				ApplyLanguage();
				_panels?.RefreshLanguage();
				_board?.Invalidate();
				RenderReturnReport();
				_ledgerVersion = (-1, -1);
				if (_session.Ready)
				{
					Refresh();
				}

				SetStatus(string.Empty);
			}
			catch (OperationCanceledException) when (this == null) { }
		}

		private void OnPanelGeometryChanged(GeometryChangedEvent evt) => UpdateUiScale();

		private void UpdateUiScale()
		{
			RenderTexture target = _panelSettings.targetTexture;
			float width = target != null ? target.width : Screen.width;
			float height = target != null ? target.height : Screen.height;
			bool portrait = width < height;
			float referenceWidth = portrait ? 400f : 1920f;
			float referenceHeight = portrait ? 720f : 1080f;
			float requestedScale = Mathf.Min(width / referenceWidth, height / referenceHeight);
			float scale = Mathf.Clamp(requestedScale, 1f, 1.5f);
			if (!Mathf.Approximately(_panelSettings.scale, scale))
			{
				_panelSettings.scale = scale;
			}
		}

		// Each office brings its own backdrop; the camera and the panel gutters share it so the scene reads as one picture.
		private void ApplyBackdrop(Color? backdrop)
		{
			StyleColor colour = backdrop.HasValue ? new StyleColor(backdrop.Value) : new StyleColor(StyleKeyword.Null);
			foreach (string name in new[] { "deskColumn", "dockBar" })
			{
				VisualElement gutter = _root.Q(name);
				if (gutter != null && gutter.style.backgroundColor != colour)
				{
					gutter.style.backgroundColor = colour;
				}
			}

			if (backdrop.HasValue && Camera.main != null)
			{
				Camera.main.backgroundColor = backdrop.Value;
			}
		}

		private void ApplyMotionPreference(bool reduced)
		{
			_root.EnableInClassList("reduce-motion", reduced);
			if (reduced)
			{
				_root.Q("statCash").RemoveFromClassList("stat-gain");
				_root.Q("statCash").RemoveFromClassList("stat-loss");
			}
		}

		private void PlayButtonClick(object target)
		{
			if (!_paused && target is VisualElement element &&
				(element as Button ?? element.GetFirstAncestorOfType<Button>()) is { enabledInHierarchy: true })
			{
				_audio?.Click();
			}
		}

		private void ApplyLanguage()
		{
			_root.Q<Label>("activity").text = _text.Get("activity");
			_root.Q<Button>("language").text = _text.Get("changeLanguage");
			_root.Q<Label>("settingsTitle").text = _text.Get("settings");
			_root.Q<Button>("settings").text =
				_text.Get(_root.Q("deskPanel").ClassListContains("desk-settings-open") ? "settingsDone" : "settings");
			_root.Q<Toggle>("reduceMotion").label = _text.Get("reduceMotion");
			_root.Q<SliderInt>("officeVolume").label = _text.Get("officeVolume");
			RenderSaveStatus(_session?.SaveStatus ?? CompanySaveStatus.Saved);
			_root.Q<Button>("askResetSave").text = _text.Get("askResetSave");
			_root.Q<Label>("resetSaveWarning").text = _text.Get("resetSaveWarning");
			_root.Q<Button>("cancelResetSave").text = _text.Get("resetSaveCancel");
			_root.Q<Button>("confirmResetSave").text = _text.Get("resetSaveConfirm");
			SetSaveSettingsStatus(_saveSettingsStatus);
			SetIconButtonLabel("zoomIn", "cameraZoomIn");
			SetIconButtonLabel("zoomOut", "cameraZoomOut");
			SetIconButtonLabel("resetCamera", "cameraReset");
			_root.Q("statCash").tooltip = _text.Get("statCash");
			_root.Q("statReputation").tooltip = _text.Get("statReputation");
			_root.Q("statDebt").tooltip = _text.Get("statDebt");
			_root.Q("statStaff").tooltip = _text.Get("statStaff");
			_root.Q("statClock").tooltip = _text.Get("statClock");
		}

		private void SetIconButtonLabel(string name, string key)
		{
			OfficeActionButton button = _root.Q<OfficeActionButton>(name);
			if (button == null)
			{
				return;
			}

			string label = _text.Get(key);
			button.SetLabel(label);
			button.SetTooltip(label);
		}

		private void SetDeskEnabled(bool enabled)
		{
			_root.Q("deskPanel").SetEnabled(enabled);
			_root.Q("officeDock").SetEnabled(enabled);
		}

		private void SetStatus(string text)
		{
			Label status = _root.Q<Label>("status");
			status.text = text;
			status.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
		}

		private void OnSaveStatusChanged(CompanySaveStatus status) => RenderSaveStatus(status);

		private void RenderSaveStatus(CompanySaveStatus status)
		{
			if (_root == null || _text == null)
			{
				return;
			}

			Label indicator = _root.Q<Label>("saveIndicator");
			if (indicator == null)
			{
				return;
			}

			string key = status switch
			{
				CompanySaveStatus.Unsaved => "saveStateUnsaved",
				CompanySaveStatus.Saving => "saveStateSaving",
				CompanySaveStatus.Failed => "saveStateFailed",
				_ => string.Empty
			};
			indicator.text = key.Length == 0 ? string.Empty : _text.Get(key);
			indicator.style.display = status == CompanySaveStatus.Saved ? DisplayStyle.None : DisplayStyle.Flex;
			indicator.EnableInClassList("save-state-unsaved", status == CompanySaveStatus.Unsaved);
			indicator.EnableInClassList("save-state-saving", status == CompanySaveStatus.Saving);
			indicator.EnableInClassList("save-state-failed", status == CompanySaveStatus.Failed);
			_root.Q<Button>("saveNow").text = _text.Get(
				status == CompanySaveStatus.Failed ? "saveRetry" : "saveNow"
			);
		}

		private void OnDestroy()
		{
			Application.wantsToQuit -= WantsToQuit;
			if (_session != null)
			{
				_session.SnapshotChanged -= RenderSnapshot;
				_session.SaveStatusChanged -= OnSaveStatusChanged;
				_session.Dispose();
			}

			_root?.UnregisterCallback<GeometryChangedEvent>(OnPanelGeometryChanged);
			if (_panelSettings != null)
			{
				_panelSettings.scale = _previousPanelScale;
			}

			_audio?.Dispose();
			_tutorial?.Dispose();
		}
	}
}