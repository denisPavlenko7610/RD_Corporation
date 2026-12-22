using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RD.Corporation
{
	public sealed class SteamSessionConsumer : MonoBehaviour
	{
		private const string OfficeSceneName = "SteamOffice";
		private SteamEntryPoint _entryPoint;
		private CompanySession _session;
		private CompanyAdvanceSnapshot _openReport;
		private string _settingsPrefix;
		private CancellationTokenSource _lifetime;
		private bool _busy;
		private bool _transitioning;
		private bool _readyForOffice;

		public static SteamSessionConsumer Create(
			SteamEntryPoint entryPoint,
			SteamBuildProfile profile,
			string settingsPrefix = null
		)
		{
			GameObject consumerObject = new(nameof(SteamSessionConsumer));
			DontDestroyOnLoad(consumerObject);
			SteamSessionConsumer consumer = consumerObject.AddComponent<SteamSessionConsumer>();
			consumer.Initialize(entryPoint, profile, settingsPrefix);
			return consumer;
		}

		public async Awaitable<bool> StartSessionAsync(CompanySaveSlot slot, CompanySave save)
		{
			if (_busy || _transitioning || _readyForOffice || slot == null || !slot.CanOpen || save == null)
			{
				return false;
			}

			_busy = true;
			_entryPoint?.SessionTransitionStarted();
			CompanySession session = null;
			try
			{
				SimulationTimeConfig timeConfig = SimulationTimeConfig.Load();
				session = new CompanySession(
					save,
					() => DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
					timeConfig.Balance,
					useSimulationRunner: true
				);
				CompanyAdvanceSnapshot report = await session.OpenAsync(_lifetime.Token, advanceOffline: false);
				if (!Application.CanStreamedLevelBeLoaded(OfficeSceneName))
				{
					throw new InvalidOperationException($"The office scene '{OfficeSceneName}' is not included in the active build.");
				}

				_session = session;
				_openReport = report;
				_readyForOffice = true;
				_transitioning = true;
				UnsubscribeFromEntryPoint();
				AsyncOperation operation = SceneManager.LoadSceneAsync(OfficeSceneName, LoadSceneMode.Single);
				if (operation == null)
				{
					throw new InvalidOperationException($"The office scene '{OfficeSceneName}' could not be loaded.");
				}

				return true;
			}
			catch (OperationCanceledException)
			{
				session?.Dispose();
				_entryPoint?.SessionTransitionFailed();
				return false;
			}
			catch (Exception exception)
			{
				session?.Dispose();
				_session = null;
				_openReport = null;
				_readyForOffice = false;
				_transitioning = false;
				Debug.LogException(exception, this);
				_entryPoint?.SessionTransitionFailed();
				return false;
			}
			finally
			{
				_busy = false;
			}
		}

		public bool TryTakeSession(
			out CompanySession session,
			out CompanyAdvanceSnapshot openReport,
			out string settingsPrefix
		)
		{
			if (!_readyForOffice || _session == null)
			{
				session = null;
				openReport = null;
				settingsPrefix = null;
				return false;
			}

			session = _session;
			openReport = _openReport;
			settingsPrefix = _settingsPrefix;
			_session = null;
			_openReport = null;
			_readyForOffice = false;
			Destroy(gameObject);
			return true;
		}

		public void OnEntryPointDestroyed()
		{
			if (_transitioning)
			{
				_entryPoint = null;
				return;
			}

			DisposeConsumer();
		}

		private void Initialize(SteamEntryPoint entryPoint, SteamBuildProfile profile, string settingsPrefix)
		{
			_entryPoint = entryPoint;
			_settingsPrefix = string.IsNullOrWhiteSpace(settingsPrefix) ? profile.SettingsPrefix : settingsPrefix;
			_lifetime = new CancellationTokenSource();
			if (_entryPoint == null)
			{
				return;
			}

			_entryPoint.NewGameRequested += OnSessionRequested;
			_entryPoint.ContinueRequested += OnSessionRequested;
			_entryPoint.LoadRequested += OnSessionRequested;
		}

		private async void OnSessionRequested(CompanySaveSlot slot, CompanySave save)
		{
			await StartSessionAsync(slot, save);
		}

		private void UnsubscribeFromEntryPoint()
		{
			if (_entryPoint == null)
			{
				return;
			}

			_entryPoint.NewGameRequested -= OnSessionRequested;
			_entryPoint.ContinueRequested -= OnSessionRequested;
			_entryPoint.LoadRequested -= OnSessionRequested;
		}

		private void DisposeConsumer()
		{
			UnsubscribeFromEntryPoint();
			_entryPoint = null;
			if (_lifetime != null)
			{
				_lifetime.Cancel();
				_lifetime.Dispose();
				_lifetime = null;
			}

			_session?.Dispose();
			_session = null;
			if (this != null)
			{
				Destroy(gameObject);
			}
		}

		private void OnDestroy()
		{
			UnsubscribeFromEntryPoint();
			if (_lifetime != null)
			{
				_lifetime.Cancel();
				_lifetime.Dispose();
				_lifetime = null;
			}

			_session?.Dispose();
			_session = null;
		}
	}
}