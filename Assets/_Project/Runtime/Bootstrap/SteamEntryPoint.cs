using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RD.Localization;
using RD.Save;
using RD.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class SteamEntryPoint : MonoBehaviour
	{
		private enum OpenRequest
		{
			Continue,
			Load
		}

		private enum ConfirmationAction
		{
			None,
			Recover,
			Delete
		}

		private readonly SettingKey<string> _language = SettingKey.String(
			"language",
			"en",
			value => value == "ru" ? "ru" : "en"
		);
		private ILocalizationService _text;
		private ISettingsService _settings;
		private CompanySaveSlots _saveSlots;
		private VisualElement _root;
		private VisualElement _mainActions;
		private VisualElement _slotPanel;
		private VisualElement _newSlotForm;
		private VisualElement _confirmationPanel;
		private ScrollView _slotList;
		private TextField _companyName;
		private Label _edition;
		private Label _status;
		private Label _slotPanelTitle;
		private Label _slotPanelStatus;
		private Label _confirmationMessage;
		private Button _continueButton;
		private Button _createSlotButton;
		private Button _confirmActionButton;
		private bool _busy;
		private bool _hasEmptySlot;
		private bool _sessionTransitionPending;
		private string _slotPanelTitleKey = "loadGame";
		private string _statusKey;
		private object[] _statusArguments = Array.Empty<object>();
		private CompanySaveSlot _pendingSlot;
		private ConfirmationAction _pendingConfirmation;
		private OpenRequest _pendingOpenRequest;
		private SteamSessionConsumer _sessionConsumer;

		public event Action<CompanySaveSlot, CompanySave> NewGameRequested;
		public event Action<CompanySaveSlot, CompanySave> ContinueRequested;
		public event Action<CompanySaveSlot, CompanySave> LoadRequested;

		public SteamBuildProfile Profile { get; private set; }

		private void Awake()
		{
			Profile = SteamBuildProfile.Active;
			_settings = new SettingsService(new PlayerPrefsKeyValueStore(Profile.SettingsPrefix));
			SimulationTimeConfig timeConfig = SimulationTimeConfig.Load();
			OfficeGridDefinition officeGrid = new(timeConfig.Balance.GetOffice("garage"));
			_saveSlots = new CompanySaveSlots(
				Profile.GetSaveDirectory(Application.persistentDataPath),
				officeGrid,
				timeConfig.Balance.Content
			);

			TextAsset english = Resources.Load<TextAsset>("SteamMenu.en");
			TextAsset russian = Resources.Load<TextAsset>("SteamMenu.ru");
			if (english == null || russian == null)
			{
				throw new InvalidOperationException("Steam menu localization resources are missing.");
			}

			PreviewLocalization provider = new(english.text, russian.text, _settings.Get(_language));
			_text = new LocalizationService(provider);
		}

		private async void Start()
		{
			_text.LocaleChanged += OnLocaleChanged;

			_root = GetComponent<UIDocument>().rootVisualElement;
			_edition = _root.Q<Label>("edition");
			_status = _root.Q<Label>("status");
			_mainActions = _root.Q<VisualElement>("main-actions");
			_slotPanel = _root.Q<VisualElement>("slot-panel");
			_newSlotForm = _root.Q<VisualElement>("new-slot-form");
			_confirmationPanel = _root.Q<VisualElement>("confirmation-panel");
			_slotList = _root.Q<ScrollView>("slot-list");
			_companyName = _root.Q<TextField>("company-name");
			_slotPanelTitle = _root.Q<Label>("slot-panel-title");
			_slotPanelStatus = _root.Q<Label>("slot-panel-status");
			_confirmationMessage = _root.Q<Label>("confirmation-message");
			_continueButton = _root.Q<Button>("continue");
			_createSlotButton = _root.Q<Button>("create-slot");
			_confirmActionButton = _root.Q<Button>("confirm-action");
			_continueButton.SetEnabled(false);
			_root.Q<Button>("new-game").clicked += () => OpenSlotScreen(showNewCompanyForm: true);
			_continueButton.clicked += RequestContinue;
			_root.Q<Button>("load-game").clicked += () => OpenSlotScreen(showNewCompanyForm: false);
			_root.Q<Button>("exit").clicked += Exit;
			_root.Q<Button>("language").clicked += ToggleLanguage;
			_createSlotButton.clicked += CreateNewSlot;
			_createSlotButton.SetEnabled(false);
			_companyName.maxLength = CompanySaveSlots.MaximumNameLength;
			_companyName.RegisterValueChangedCallback(_ => UpdateCreateButton());
			_confirmActionButton.clicked += ConfirmPendingAction;
			_root.Q<Button>("cancel-action").clicked += CancelConfirmation;
			_root.Q<Button>("back-menu").clicked += CloseSlotScreen;
			_slotPanel.style.display = DisplayStyle.None;
			_newSlotForm.style.display = DisplayStyle.None;
			_confirmationPanel.style.display = DisplayStyle.None;
			_sessionConsumer = SteamSessionConsumer.Create(this, Profile);
			UpdateText();
			await RefreshSlotsAsync();
		}

		private void OnDestroy()
		{
			if (_text != null)
			{
				_text.LocaleChanged -= OnLocaleChanged;
			}
			_sessionConsumer?.OnEntryPointDestroyed();
		}

		private void OpenSlotScreen(bool showNewCompanyForm)
		{
			_mainActions.style.display = DisplayStyle.None;
			_slotPanel.style.display = DisplayStyle.Flex;
			_newSlotForm.style.display = showNewCompanyForm ? DisplayStyle.Flex : DisplayStyle.None;
			_companyName.value = string.Empty;
			_slotPanelTitleKey = showNewCompanyForm ? "newGameTitle" : "loadGame";
			_slotPanelStatus.text = string.Empty;
			ClearConfirmation();
			UpdateText();
			_ = RefreshSlotsAsync();
		}

		private void CloseSlotScreen()
		{
			_slotPanel.style.display = DisplayStyle.None;
			_mainActions.style.display = DisplayStyle.Flex;
			ClearConfirmation();
		}

		private async void RequestContinue()
		{
			_busy = true;
			_continueButton.SetEnabled(false);
			try
			{
				CompanySaveSlot slot = await _saveSlots.GetContinueSlotAsync();
				if (slot == null)
				{
					SetStatus("continueUnavailable");
					return;
				}

				if (slot.Status == CompanySaveSlotStatus.RecoveryAvailable)
				{
					ShowRecoveryConfirmation(slot, OpenRequest.Continue);
					return;
				}

				await OpenSelectedSlotAsync(slot, OpenRequest.Continue, confirmBackupRecovery: false);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidSaveDataException)
			{
				SetStatus("slotOpenFailed");
			}
			finally
			{
				_busy = false;
				await RefreshSlotsAsync();
			}
		}

		private async void CreateNewSlot()
		{
			string name = _companyName.value?.Trim();
			long utcSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(utcSeconds, unchecked((int)utcSeconds), balance);
			_busy = true;
			_createSlotButton.SetEnabled(false);
			try
			{
				CompanySaveSlot slot = await _saveSlots.CreateSlotAsync(name, state, utcSeconds);
				CompanySave save = await _saveSlots.OpenSlotAsync(slot.Id, utcSeconds, confirmBackupRecovery: false);
				CompanySaveSlot openedSlot = new(slot.Id, slot.Number, slot.Name, slot.CreatedUtcSeconds, utcSeconds, CompanySaveSlotStatus.Ready);
				SetStatus("slotOpened", openedSlot.Name);
				NewGameRequested?.Invoke(openedSlot, save);
			}
			catch (CompanySaveSlotsFullException)
			{
				_slotPanelStatus.text = _text.Get("slotsFull");
			}
			catch (InvalidOperationException)
			{
				SetStatus("slotCreateFailed");
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidSaveDataException)
			{
				SetStatus("slotCreateFailed");
			}
			finally
			{
				_busy = false;
				await RefreshSlotsAsync();
			}
		}

		private async Awaitable OpenSelectedSlotAsync(CompanySaveSlot slot, OpenRequest request, bool confirmBackupRecovery)
		{
			try
			{
				long utcSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
				CompanySave save = await _saveSlots.OpenSlotAsync(slot.Id, utcSeconds, confirmBackupRecovery);
				CompanySaveSlotStatus openedStatus = confirmBackupRecovery ? CompanySaveSlotStatus.Ready : slot.Status;
				CompanySaveSlot openedSlot = new(slot.Id, slot.Number, slot.Name, slot.CreatedUtcSeconds, utcSeconds, openedStatus);
				SetStatus("slotOpened", openedSlot.Name);
				switch (request)
				{
					case OpenRequest.Continue:
						ContinueRequested?.Invoke(openedSlot, save);
						break;
					case OpenRequest.Load:
						LoadRequested?.Invoke(openedSlot, save);
						break;
				}
			}
			catch (CompanySaveRecoveryRequiredException)
			{
				ShowRecoveryConfirmation(slot, request);
			}
			catch (NotSupportedException)
			{
				SetStatus("slotIncompatible");
			}
			catch (InvalidSaveDataException)
			{
				SetStatus("slotCorrupt");
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
			{
				SetStatus("slotOpenFailed");
			}
		}

		private async void RequestOpenSlot(CompanySaveSlot slot)
		{
			if (slot.Status == CompanySaveSlotStatus.RecoveryAvailable)
			{
				ShowRecoveryConfirmation(slot, OpenRequest.Load);
				return;
			}

			_busy = true;
			try
			{
				await OpenSelectedSlotAsync(slot, OpenRequest.Load, confirmBackupRecovery: false);
			}
			finally
			{
				_busy = false;
				await RefreshSlotsAsync();
			}
		}

		private void ShowRecoveryConfirmation(CompanySaveSlot slot, OpenRequest request)
		{
			_pendingSlot = slot;
			_pendingConfirmation = ConfirmationAction.Recover;
			_pendingOpenRequest = request;
			_confirmationMessage.text = _text.Get("recoveryConfirmation", slot.Name);
			_confirmActionButton.text = _text.Get("confirmRecovery");
			_confirmationPanel.style.display = DisplayStyle.Flex;
		}

		private void ShowDeleteConfirmation(CompanySaveSlot slot)
		{
			_pendingSlot = slot;
			_pendingConfirmation = ConfirmationAction.Delete;
			_confirmationMessage.text = _text.Get("deleteConfirmation", GetSlotDisplayName(slot));
			_confirmActionButton.text = _text.Get("confirmDelete");
			_confirmationPanel.style.display = DisplayStyle.Flex;
		}

		private async void ConfirmPendingAction()
		{
			CompanySaveSlot slot = _pendingSlot;
			ConfirmationAction action = _pendingConfirmation;
			OpenRequest request = _pendingOpenRequest;
			ClearConfirmation();
			if (slot == null || action == ConfirmationAction.None)
			{
				return;
			}

			_busy = true;
			try
			{
				if (action == ConfirmationAction.Delete)
				{
					await _saveSlots.DeleteSlotAsync(slot.Id, confirmDelete: true);
					SetStatus("slotDeleted", GetSlotDisplayName(slot));
				}
				else
				{
					await OpenSelectedSlotAsync(slot, request, confirmBackupRecovery: true);
				}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
			{
				SetStatus(action == ConfirmationAction.Delete ? "slotDeleteFailed" : "slotOpenFailed");
			}
			finally
			{
				_busy = false;
				await RefreshSlotsAsync();
			}
		}

		private void CancelConfirmation()
		{
			ClearConfirmation();
		}

		private void ClearConfirmation()
		{
			_pendingSlot = null;
			_pendingConfirmation = ConfirmationAction.None;
			_confirmationPanel.style.display = DisplayStyle.None;
		}

		private async Awaitable RefreshSlotsAsync()
		{
			if (_sessionTransitionPending || _saveSlots == null || _slotList == null)
			{
				return;
			}

			try
			{
				IReadOnlyList<CompanySaveSlot> slots = await _saveSlots.ListAsync();
				_slotList.Clear();
				foreach (CompanySaveSlot slot in slots)
					AddSlotRow(slot);

				_hasEmptySlot = slots.Any(slot => slot.Status == CompanySaveSlotStatus.Empty);
				_continueButton.SetEnabled(!_busy && slots.Any(slot => slot.CanOpen));
				_slotPanelStatus.text = slots.All(slot => slot.Status == CompanySaveSlotStatus.Empty)
					? _text.Get("noSavedCompanies")
					: _newSlotForm.style.display == DisplayStyle.Flex && !_hasEmptySlot
						? _text.Get("slotsFull")
						: string.Empty;
				UpdateCreateButton();
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidSaveDataException or NotSupportedException)
			{
				_continueButton.SetEnabled(false);
				_slotPanelStatus.text = _text.Get("slotsUnavailable");
				SetStatus("slotsUnavailable");
			}
		}

		private void AddSlotRow(CompanySaveSlot slot)
		{
			VisualElement row = new();
			row.AddToClassList("slot-row");
			VisualElement details = new();
			details.AddToClassList("slot-details");
			Label name = new(slot.Status == CompanySaveSlotStatus.Empty
				? _text.Get("emptySlot", slot.Number)
				: string.IsNullOrEmpty(slot.Name) ? _text.Get("slotFallbackName", slot.Number) : slot.Name);
			name.AddToClassList("slot-name");
			details.Add(name);

			if (slot.Status != CompanySaveSlotStatus.Empty)
			{
				Label state = new(_text.Get(GetSlotStatusKey(slot.Status)));
				state.AddToClassList("slot-meta");
				details.Add(state);
				Label dates = new(_text.Get("slotDates", FormatTimestamp(slot.CreatedUtcSeconds), FormatTimestamp(slot.LastOpenedUtcSeconds)));
				dates.AddToClassList("slot-meta");
				details.Add(dates);
			}

			row.Add(details);
			VisualElement actions = new();
			actions.AddToClassList("slot-actions");
			if (slot.CanOpen)
			{
				Button open = new();
				open.text = _text.Get(slot.Status == CompanySaveSlotStatus.RecoveryAvailable ? "recoverSlot" : "openSlot");
				open.AddToClassList("slot-action");
				open.SetEnabled(!_busy);
				open.clicked += () => RequestOpenSlot(slot);
				actions.Add(open);
			}
			if (slot.CanDelete)
			{
				Button delete = new();
				delete.text = _text.Get("deleteSlot");
				delete.AddToClassList("slot-action");
				delete.SetEnabled(!_busy);
				delete.clicked += () => ShowDeleteConfirmation(slot);
				actions.Add(delete);
			}

			row.Add(actions);
			_slotList.Add(row);
		}

		private void UpdateCreateButton()
		{
			if (_createSlotButton == null || _companyName == null)
			{
				return;
			}

			string name = _companyName.value?.Trim();
			bool validName = !string.IsNullOrWhiteSpace(name) && name.Length <= CompanySaveSlots.MaximumNameLength && !name.Any(char.IsControl);
			_createSlotButton.SetEnabled(!_busy && _hasEmptySlot && validName);
		}

		private void SetStatus(string key, params object[] arguments)
		{
			_statusKey = key;
			_statusArguments = arguments ?? Array.Empty<object>();
			_status.text = _text.Get(_statusKey, _statusArguments);
		}

		internal void SessionTransitionStarted()
		{
			_sessionTransitionPending = true;
		}

		internal void SessionTransitionFailed()
		{
			_sessionTransitionPending = false;
			SetStatus("slotOpenFailed");
			_ = RefreshSlotsAsync();
		}

		private string FormatTimestamp(long utcSeconds)
		{
			if (utcSeconds <= 0)
			{
				return _text.Get("never");
			}

			try
			{
				return DateTimeOffset.FromUnixTimeSeconds(utcSeconds).UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
			}
			catch (ArgumentOutOfRangeException)
			{
				return _text.Get("unknownDate");
			}
		}

		private static string GetSlotStatusKey(CompanySaveSlotStatus status) => status switch
		{
			CompanySaveSlotStatus.Ready => "slotReady",
			CompanySaveSlotStatus.RecoveryAvailable => "slotRecoveryAvailable",
			CompanySaveSlotStatus.Missing => "slotMissing",
			CompanySaveSlotStatus.Corrupt => "slotCorrupt",
			CompanySaveSlotStatus.Incompatible => "slotIncompatible",
			CompanySaveSlotStatus.MetadataMissing => "slotMetadataMissing",
			CompanySaveSlotStatus.MetadataCorrupt => "slotMetadataCorrupt",
			_ => "slotMissing"
		};

		private string GetSlotDisplayName(CompanySaveSlot slot) =>
			string.IsNullOrEmpty(slot.Name) ? _text.Get("slotFallbackName", slot.Number) : slot.Name;

		private void Exit()
		{
#if UNITY_EDITOR
			UnityEditor.EditorApplication.isPlaying = false;
#else
			Application.Quit();
#endif
		}

		private async void ToggleLanguage()
		{
			string locale = _text.CurrentLocale == "ru" ? "en" : "ru";
			await _text.SetLocaleAsync(locale);
			_settings.Set(_language, locale);
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			UpdateText();
			_ = RefreshSlotsAsync();
		}

		private void UpdateText()
		{
			if (_root == null)
			{
				return;
			}

			_root.Q<Label>("title").text = _text.Get("title");
			_root.Q<Label>("tagline").text = _text.Get("tagline");
			_root.Q<Button>("new-game").text = _text.Get("newGame");
			_continueButton.text = _text.Get("continue");
			_root.Q<Button>("load-game").text = _text.Get("load");
			_root.Q<Button>("exit").text = _text.Get("exit");
			_root.Q<Button>("language").text = _text.CurrentLocale.ToUpperInvariant();
			_edition.text = _text.Get("edition", Profile.Edition, SteamBuildProfile.SaveSchemaVersion);
			_companyName.label = _text.Get("companyName");
			_createSlotButton.text = _text.Get("createCompany");
			_root.Q<Button>("back-menu").text = _text.Get("backToMenu");
			_root.Q<Button>("cancel-action").text = _text.Get("cancel");
			_slotPanelTitle.text = _text.Get(_slotPanelTitleKey);
			if (_pendingConfirmation == ConfirmationAction.Recover && _pendingSlot != null)
			{
				_confirmationMessage.text = _text.Get("recoveryConfirmation", _pendingSlot.Name);
			}
			else if (_pendingConfirmation == ConfirmationAction.Delete && _pendingSlot != null)
			{
				_confirmationMessage.text = _text.Get("deleteConfirmation", GetSlotDisplayName(_pendingSlot));
			}
			if (_pendingConfirmation == ConfirmationAction.Recover)
			{
				_confirmActionButton.text = _text.Get("confirmRecovery");
			}
			else if (_pendingConfirmation == ConfirmationAction.Delete)
			{
				_confirmActionButton.text = _text.Get("confirmDelete");
			}

			_status.text = _statusKey == null
				? _text.Get("continueUnavailable")
				: _text.Get(_statusKey, _statusArguments);
		}
	}
}