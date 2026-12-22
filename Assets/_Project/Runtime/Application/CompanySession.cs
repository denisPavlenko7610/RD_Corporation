using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using RD.Foundation;
using UnityEngine;

namespace RD.Corporation
{
	public enum CompanySaveStatus
	{
		Saved,
		Unsaved,
		Saving,
		Failed
	}

	public sealed class CompanySession : IDisposable
	{
		private readonly CompanySave _save;
		private readonly Func<long> _utcNow;
		private readonly int _secondsPerWeek;
		private readonly RescueRules _rescueRules;
		private readonly CompanyBalance _balance;
		private readonly OfficeGridDefinition _officeGrid;
		private readonly SimulationControl _simulationControl;
		private readonly SimulationRunner _simulationRunner;
		private readonly AsyncGate _gate = new();
		private readonly CancellationTokenSource _lifetime = new();
		private readonly object _lifecycleLock = new();
		private CompanyState _state;
		private CompanyState _previewState;
		private CompanySimulation _previewSimulation;
		private CompanyQuerySnapshot _querySnapshot;
		private AdvanceReport _lastReport;
		private long _revision;
		private bool _previewDirty;
		private bool _saveRetryPending;
		private int _disposed;
		private long _simulationUtcSeconds;

		public CompanySession(CompanySave save, Func<long> utcNow)
			: this(save, utcNow, CompanySimulation.PeriodSeconds, RescueRules.Disabled)
		{
		}

		public CompanySession(CompanySave save, Func<long> utcNow, int secondsPerWeek)
			: this(save, utcNow, secondsPerWeek, RescueRules.Disabled)
		{
		}

		public CompanySession(CompanySave save, Func<long> utcNow, int secondsPerWeek, bool useSimulationRunner)
			: this(save, utcNow, secondsPerWeek, useSimulationRunner, RescueRules.Disabled)
		{
		}

		public CompanySession(CompanySave save, Func<long> utcNow, int secondsPerWeek, RescueRules rescueRules)
			: this(save, utcNow, secondsPerWeek, useSimulationRunner: false, rescueRules, null)
		{
		}

		public CompanySession(
			CompanySave save,
			Func<long> utcNow,
			CompanyBalance balance,
			bool useSimulationRunner,
			OfficeGridDefinition officeGrid = null
		)
			: this(
				save,
				utcNow,
				(balance ?? throw new ArgumentNullException(nameof(balance))).SecondsPerWeek,
				useSimulationRunner,
				balance.RescueRules,
				balance,
				officeGrid
			)
		{
		}

		public CompanySession(
			CompanySave save,
			Func<long> utcNow,
			int secondsPerWeek,
			bool useSimulationRunner,
			RescueRules rescueRules,
			CompanyBalance balance = null,
			OfficeGridDefinition officeGrid = null
		)
		{
			_save = save ?? throw new ArgumentNullException(nameof(save));
			_utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
			_rescueRules = rescueRules ?? throw new ArgumentNullException(nameof(rescueRules));
			_balance = balance;
			_officeGrid = officeGrid ?? (balance == null
				? OfficeGridDefinition.LegacyAndroid
				: new OfficeGridDefinition(balance.GetOffice("garage")));
			if (secondsPerWeek <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(secondsPerWeek));
			}

			_secondsPerWeek = secondsPerWeek;
			if (useSimulationRunner)
			{
				_simulationUtcSeconds = utcNow();
				_simulationControl = new SimulationControl(_balance?.SpeedMultipliers ?? new[] { 1, 2, 4 });
				_simulationRunner = new SimulationRunner(
					_simulationControl,
					TimeSpan.FromSeconds(1),
					maxCatchUpStepsPerFrame: 8
				);
			}
		}

		public bool Ready => Volatile.Read(ref _disposed) == 0 && _state != null;

		public bool UsesSimulationRunner => _simulationRunner != null;

		public int SelectedSpeedMultiplier => _simulationControl?.SelectedSpeedMultiplier ?? 1;

		public bool SimulationPaused => _simulationControl?.IsPaused ?? false;

		public SimulationPauseReason PauseReasons => _simulationControl?.PauseReasons ?? SimulationPauseReason.None;

		public void SetSpeed(int speedMultiplier)
		{
			RequireSimulationControl().SetSpeed(speedMultiplier);
		}

		public bool SetPauseReason(SimulationPauseReason reason, bool paused)
		{
			SimulationControl control = RequireSimulationControl();
			return paused ? control.AddPauseReason(reason) : control.RemovePauseReason(reason);
		}

		public int AdvanceFrame(TimeSpan elapsed)
		{
			if (elapsed < TimeSpan.Zero)
			{
				throw new ArgumentOutOfRangeException(nameof(elapsed));
			}

			if (_simulationRunner == null || !Ready)
			{
				return 0;
			}

			int steps = _simulationRunner.AdvanceFrame(elapsed);
			if (steps == 0)
			{
				return 0;
			}

			long stepTicks = _simulationRunner.FixedStepDuration.Ticks;
			if (stepTicks % TimeSpan.TicksPerSecond != 0)
			{
				throw new InvalidOperationException("The simulation runner must use whole-second fixed steps.");
			}

			long stepSeconds = stepTicks / TimeSpan.TicksPerSecond;
			for (int step = 0; step < steps; step++)
			{
				long simulationUtc;
				lock (_lifecycleLock)
				{
					EnsureActive(default);
					_simulationUtcSeconds = checked(_simulationUtcSeconds + stepSeconds);
					simulationUtc = _simulationUtcSeconds;
				}

				AdvanceProjection(simulationUtc, offline: false);
			}

			return steps;
		}

		public bool HasUnsavedChanges => _previewDirty;
		public CompanySaveStatus SaveStatus { get; private set; } = CompanySaveStatus.Saved;
		public bool Recovered { get; private set; }
		public event Action<CompanyQuerySnapshot> SnapshotChanged;
		public event Action<CompanySaveStatus> SaveStatusChanged;

		public CompanyQuerySnapshot QuerySnapshot
		{
			get
			{
				lock (_lifecycleLock)
				{
					ThrowIfDisposed();
					if (!Ready)
					{
						return null;
					}

					AdvanceProjection(CurrentUtcSeconds(), offline: false);
					return _querySnapshot;
				}
			}
		}

		public async Awaitable<CompanyAdvanceSnapshot> OpenAsync(
			CancellationToken token = default,
			bool advanceOffline = true
		)
		{
			using CancellationTokenSource linked = LinkToken(token);
			CancellationToken operationToken = linked.Token;
			using (await _gate.EnterAsync(operationToken))
			{
				EnsureActive(operationToken);
				CloseLoadedSession(operationToken);

				(CompanyState state, bool recovered) = await _save.LoadAsync(operationToken);
				EnsureActive(operationToken);
				long utc = CurrentUtcSeconds();
				bool requiresSave = state == null ||
					recovered ||
					state.UtcSeconds < utc ||
					state.Schema < CompanySimulation.Schema;
				state ??= CompanySimulation.Create(utc, (int)utc, _balance, _officeGrid);
				OfficeGridDefinition officeGrid = OfficeGridFor(state);
				CompanySimulation.Upgrade(state, _rescueRules, _balance, officeGrid);
				CompanySimulation simulation = new(state, _rescueRules, _balance, officeGrid);
				requiresSave |= simulation.RefreshRescueOffer();
				AdvanceReport report;
				if (advanceOffline)
				{
					report = simulation.AdvanceTo(utc, offline: true);
				}
				else
				{
					state.UtcSeconds = Math.Max(state.UtcSeconds, utc);
					report = new AdvanceReport();
				}

				if (requiresSave)
				{
					await CommitAsync(state, operationToken);
				}
				else
				{
					SetState(state, operationToken);
				}

				EnsureActive(operationToken);
				SetRecovered(recovered, operationToken);
				ResetProjection(report, publish: true, token: operationToken);
				return new CompanyAdvanceSnapshot(report);
			}
		}

		public CompanyForecast Forecast(int orderId, bool reuse)
		{
			_ = QuerySnapshot;
			CompanyState state = RequireSnapshot();
			OrderState order = state.Orders.Find(item => item.Id == orderId);
			long horizonSeconds = order == null
				? _balance?.SettlementPeriodSeconds ?? CompanySimulation.PeriodSeconds
				: OrderCatalog.Get(order.TemplateId).DueSeconds * 2L;
			return CompanyForecaster.Estimate(
				state, orderId, reuse, horizonSeconds, _rescueRules, _balance, OfficeGridFor(state));
		}

		public ProjectForecast ForecastProject(GameDesignRecipe recipe)
		{
			_ = QuerySnapshot;
			CompanyState state = RequireSnapshot();
			return _balance == null ? null : ProjectForecaster.Estimate(state, recipe, _balance);
		}

		public CompanyFinanceForecast FinanceForecast(int horizonWeeks)
		{
			_ = QuerySnapshot;
			return CompanyFinanceForecaster.Estimate(
				RequireSnapshot(),
				horizonWeeks,
				_secondsPerWeek,
				_balance?.LongForecastWeeks ?? SimulationTimeConfig.Load().LongForecastWeeks,
				_balance
			);
		}

		public FurniturePlacementPreview PreviewFurniturePlacement(FurnitureKind kind, int x, int z, int rotation, int moveId = 0)
		{
			_ = QuerySnapshot;
			CompanyState previewState = RequireSnapshot();
			FurnitureState stored = moveId == 0 ? null : previewState.StoredFurniture.Find(item => item.Id == moveId);
			PlacementIssue issue = stored == null
				? _previewSimulation.PreviewPlacement(kind, x, z, rotation, moveId)
				: _previewSimulation.PreviewStoredPlacement(moveId, x, z, rotation);
			if (issue != PlacementIssue.Valid)
			{
				return new FurniturePlacementPreview(_querySnapshot.Revision, issue,
					Array.Empty<(int, int)>(), Array.Empty<CompanyLayoutEffectSnapshot>());
			}

			List<FurnitureState> layout = previewState.Furniture
				.Where(item => item.Id != moveId)
				.Select(item => new FurnitureState
				{
					Id = item.Id,
					Kind = item.Kind,
					DefinitionId = item.DefinitionId,
					X = item.X,
					Z = item.Z,
					Rotation = item.Rotation,
					PaidPrice = item.PaidPrice
				})
				.ToList();
			FurnitureState preview = new()
			{
				Id = moveId,
				Kind = kind,
				DefinitionId = stored?.DefinitionId ?? _balance?.FurnitureId(kind),
				X = x,
				Z = z,
				Rotation = rotation,
				PaidPrice = stored?.PaidPrice ?? 0
			};
			layout.Add(preview);
			OfficeGridDefinition officeGrid = OfficeGridFor(previewState);
			IReadOnlyList<(int X, int Z)> route = officeGrid.IsLegacyAndroid
				? OfficeGrid.Route(preview, layout, previewState.Expanded)
				: _balance == null
					? OfficeGrid.Route(preview, layout, officeGrid)
					: OfficeGrid.Route(preview, layout, officeGrid, _balance.Content);
			CompanyLayoutEffectSnapshot[] effects = _previewSimulation.PreviewLayoutEffects(layout)
				.Select(effect => new CompanyLayoutEffectSnapshot(effect))
				.ToArray();
			return new FurniturePlacementPreview(_querySnapshot.Revision, issue, route, effects);
		}

		public OfficeRelocationDraft CreateOfficeRelocationDraft(string targetOfficeId)
		{
			_ = QuerySnapshot;
			return _previewSimulation.CreateOfficeRelocationDraft(targetOfficeId, _querySnapshot.Revision);
		}

		public OfficeRelocationPreview PreviewOfficeRelocation(OfficeRelocationDraft draft)
		{
			if (draft == null)
			{
				throw new ArgumentNullException(nameof(draft));
			}

			_ = QuerySnapshot;
			if (draft.ExpectedRevision != _querySnapshot.Revision)
			{
				return new OfficeRelocationPreview(false, "office.stale_placement", 0,
					_previewSimulation.MonthlyRentCost, 0, _previewState.Employees.Count, 0, PlacementIssue.Valid);
			}

			return _previewSimulation.PreviewOfficeRelocation(draft);
		}

		public async Awaitable<CompanyAdvanceSnapshot> CheckpointAsync(bool offline, CancellationToken token = default)
		{
			using CancellationTokenSource linked = LinkToken(token);
			CancellationToken operationToken = linked.Token;
			using (await _gate.EnterAsync(operationToken))
			{
				EnsureActive(operationToken);
				AdvanceReport report = AdvanceProjection(CurrentUtcSeconds(), offline);
				if (_previewDirty && (_saveRetryPending || AutosaveIsDue()))
				{
					CompanyState next = _save.Copy(_previewState);
					await CommitAsync(next, operationToken);
					EnsureActive(operationToken);
					ResetProjection(report, publish: true, token: operationToken);
				}

				return new CompanyAdvanceSnapshot(report);
			}
		}

		public async Awaitable<CommandResult> ExecuteAsync(CompanyCommand command, CancellationToken token = default)
		{
			if (command == null)
			{
				throw new ArgumentNullException(nameof(command));
			}

			using CancellationTokenSource linked = LinkToken(token);
			CancellationToken operationToken = linked.Token;
			using (await _gate.EnterAsync(operationToken))
			{
				EnsureActive(operationToken);
				AdvanceProjection(CurrentUtcSeconds(), offline: false);
				if ((command is BuildFurnitureCommand || command is MoveFurnitureCommand ||
					command is PlaceStoredFurnitureCommand || command is RelocateOfficeCommand) &&
					command.ExpectedRevision == null)
				{
					return CommandResult.Rejected("office.revision_required");
				}

				if (command.ExpectedRevision is long expectedRevision && expectedRevision != _querySnapshot.Revision)
				{
					return CommandResult.Rejected("office.stale_placement", expectedRevision, _querySnapshot.Revision);
				}

				CompanyState next = _save.Copy(_previewState);
				CompanySimulation simulation = new(next, _rescueRules, _balance, OfficeGridFor(next));
				CommandResult result = simulation.ExecuteCommand(command);
				if (!result.Succeeded)
				{
					return result;
				}

				try
				{
					await CommitAsync(next, operationToken);
				}
				catch
				{
					if (Ready && command is not RelocateOfficeCommand)
					{
						SetPendingProjection(next, operationToken);
					}

					throw;
				}

				EnsureActive(operationToken);
				ResetProjection(_lastReport, publish: true, token: operationToken);
				return result;
			}
		}

		public async Awaitable SaveNowAsync(CancellationToken token = default)
		{
			using CancellationTokenSource linked = LinkToken(token);
			CancellationToken operationToken = linked.Token;
			using (await _gate.EnterAsync(operationToken))
			{
				EnsureActive(operationToken);
				AdvanceProjection(CurrentUtcSeconds(), offline: false);
				CompanyState next = _save.Copy(_previewState);
				await CommitAsync(next, operationToken);
				EnsureActive(operationToken);
				ResetProjection(_lastReport, publish: true, token: operationToken);
			}
		}

		public async Awaitable ResumeAsync(CancellationToken token = default)
		{
			using CancellationTokenSource linked = LinkToken(token);
			CancellationToken operationToken = linked.Token;
			using (await _gate.EnterAsync(operationToken))
			{
				EnsureActive(operationToken);
				CompanyState preview = RequireSnapshot();
				long utc = CurrentUtcSeconds();
				bool timestampChanged = utc > preview.UtcSeconds;
				if (!timestampChanged && !_previewDirty && !_saveRetryPending)
				{
					return;
				}

				CompanyState next = _save.Copy(preview);
				next.UtcSeconds = Math.Max(next.UtcSeconds, utc);
				await CommitAsync(next, operationToken);
				EnsureActive(operationToken);
				ResetProjection(new AdvanceReport(), publish: true, token: operationToken);
			}
		}

		public async Awaitable ResetAsync(CancellationToken token = default)
		{
			using CancellationTokenSource linked = LinkToken(token);
			CancellationToken operationToken = linked.Token;
			using (await _gate.EnterAsync(operationToken))
			{
				EnsureActive(operationToken);
				if (!Ready)
				{
					throw new InvalidOperationException("Open the company first.");
				}

				long utc = CurrentUtcSeconds();
				CompanyState fresh = CompanySimulation.Create(utc, (int)utc, _balance, _officeGrid);
				await _save.ReplaceWithNewCompanyAsync(fresh, checked(_save.SnapshotRevision + 1), operationToken);
				EnsureActive(operationToken);
				SetState(fresh, operationToken);
				SetRecovered(false, operationToken);
				ResetProjection(new AdvanceReport(), publish: true, token: operationToken);
			}
		}

		public void Dispose()
		{
			lock (_lifecycleLock)
			{
				if (_disposed != 0)
				{
					return;
				}

				_lifetime.Cancel();
				Volatile.Write(ref _disposed, 1);
				SnapshotChanged = null;
				SaveStatusChanged = null;
				ClearLoadedSession();
			}

			_lifetime.Dispose();
		}

		private CancellationTokenSource LinkToken(CancellationToken token)
		{
			lock (_lifecycleLock)
			{
				ThrowIfDisposed();
				return CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
			}
		}

		private void CloseLoadedSession(CancellationToken token)
		{
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				ClearLoadedSession();
			}
		}

		private void ClearLoadedSession()
		{
			_state = null;
			_previewState = null;
			_previewSimulation = null;
			_querySnapshot = null;
			_lastReport = null;
			_previewDirty = false;
			_saveRetryPending = false;
			Recovered = false;
			SetSaveStatus(CompanySaveStatus.Saved);
		}

		private void SetState(CompanyState state, CancellationToken token)
		{
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				_state = state;
			}
		}

		private void SetRecovered(bool recovered, CancellationToken token)
		{
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				Recovered = recovered;
			}
		}

		private void EnsureActive(CancellationToken token)
		{
			token.ThrowIfCancellationRequested();
			ThrowIfDisposed();
		}

		private void ThrowIfDisposed()
		{
			if (Volatile.Read(ref _disposed) != 0)
			{
				throw new ObjectDisposedException(nameof(CompanySession));
			}
		}

		private long CurrentUtcSeconds()
		{
			if (_simulationRunner == null)
			{
				return _utcNow();
			}

			lock (_lifecycleLock)
			{
				ThrowIfDisposed();
				return _simulationUtcSeconds;
			}
		}

		private SimulationControl RequireSimulationControl()
		{
			ThrowIfDisposed();
			return _simulationControl ?? throw new InvalidOperationException(
				"Simulation controls are available only for runner-backed sessions."
			);
		}

		private CompanyState RequireSnapshot()
		{
			ThrowIfDisposed();
			return _previewState ?? throw new InvalidOperationException("Open the company first.");
		}

		private async Awaitable CommitAsync(CompanyState state, CancellationToken token)
		{
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				SetSaveStatus(CompanySaveStatus.Saving);
			}

			try
			{
				await _save.WriteAsync(state, checked(_save.SnapshotRevision + 1), token);
				SetState(state, token);
				lock (_lifecycleLock)
				{
					EnsureActive(token);
					_saveRetryPending = false;
					SetSaveStatus(CompanySaveStatus.Saved);
				}
			}
			catch
			{
				lock (_lifecycleLock)
				{
					if (_disposed == 0)
					{
						_saveRetryPending = true;
						SetSaveStatus(CompanySaveStatus.Failed);
					}
				}

				throw;
			}
		}

		private bool AutosaveIsDue()
		{
			lock (_lifecycleLock)
			{
				return _state != null &&
					_previewState.GameSeconds / _secondsPerWeek >
					_state.GameSeconds / _secondsPerWeek;
			}
		}

		private void SetPendingProjection(CompanyState state, CancellationToken token)
		{
			CompanyState previewState = _save.Copy(state);
			CompanySimulation previewSimulation = new(previewState, _rescueRules, _balance, OfficeGridFor(previewState));
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				_previewState = previewState;
				_previewSimulation = previewSimulation;
				_previewDirty = true;
				PublishSnapshot(token);
			}
		}

		private void SetSaveStatus(CompanySaveStatus status)
		{
			if (SaveStatus == status)
			{
				return;
			}

			SaveStatus = status;
			SaveStatusChanged?.Invoke(status);
		}

		private AdvanceReport AdvanceProjection(long utc, bool offline)
		{
			lock (_lifecycleLock)
			{
				CompanyState state = RequireSnapshot();
				long previousGameSeconds = state.GameSeconds;
				long previousUtcSeconds = state.UtcSeconds;
				AdvanceReport report = _previewSimulation.AdvanceTo(utc, offline);
				bool stateChanged = state.GameSeconds != previousGameSeconds || state.UtcSeconds != previousUtcSeconds;
				bool reportChanged = report.ClockRolledBack && _lastReport?.ClockRolledBack != true;
				if (stateChanged || reportChanged)
				{
					_lastReport = report;
					_previewDirty |= stateChanged;
					if (stateChanged && SaveStatus != CompanySaveStatus.Failed)
					{
						SetSaveStatus(CompanySaveStatus.Unsaved);
					}

					PublishSnapshot();
				}

				return report;
			}
		}

		private void ResetProjection(AdvanceReport report, bool publish, CancellationToken token)
		{
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				_lastReport = report;
				ResetProjectionState(_state, token);
				if (publish)
				{
					PublishSnapshot(token);
				}
			}
		}

		private void ResetProjectionState(CompanyState state, CancellationToken token)
		{
			CompanyState previewState = _save.Copy(state);
			CompanySimulation previewSimulation = new(previewState, _rescueRules, _balance, OfficeGridFor(previewState));
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				_previewState = previewState;
				_previewSimulation = previewSimulation;
				_previewDirty = false;
				_saveRetryPending = false;
				SetSaveStatus(CompanySaveStatus.Saved);
			}
		}

		private void PublishSnapshot(CancellationToken token = default)
		{
			lock (_lifecycleLock)
			{
				EnsureActive(token);
				_revision = checked(_revision + 1);
				_querySnapshot = CompanyQuerySnapshot.Create(_revision, _previewState, _lastReport, _previewSimulation);
				SnapshotChanged?.Invoke(_querySnapshot);
			}
		}

		private OfficeGridDefinition OfficeGridFor(CompanyState state)
		{
			if (_balance == null || _officeGrid.IsLegacyAndroid)
			{
				return _officeGrid;
			}

			string officeId = string.IsNullOrWhiteSpace(state.OfficeId) ? "garage" : state.OfficeId;
			return new OfficeGridDefinition(_balance.GetOffice(officeId));
		}
	}
}