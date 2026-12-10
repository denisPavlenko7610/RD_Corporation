using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using RD.Foundation;
using RD.Save;
using UnityEngine;

namespace RD.Corporation
{
	public sealed class CompanySave
	{
		private const string Slot = "company";
		private readonly string _directory;
		private readonly FileSaveStorage _storage;
		private readonly string _primaryPath;
		private readonly AsyncGate _operationGate = new();
		private readonly UnityJsonSaveSerializer _serializer = new();
		private bool _replaceInvalidPrimary;
		private bool _revisionLoaded;
		private long _snapshotRevision;

		internal long SnapshotRevision => _snapshotRevision;

		public CompanySave(string directory)
		{
			_directory = Path.GetFullPath(directory);
			_storage = new FileSaveStorage(_directory);
			_primaryPath = Path.Combine(_directory, Slot + ".json");
		}

		public async Awaitable<(CompanyState State, bool Recovered)> LoadAsync(CancellationToken token = default)
		{
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					_revisionLoaded = false;
					_snapshotRevision = 0;
					_replaceInvalidPrimary = false;
					try
					{
						string payload = await _storage.ReadAsync(Slot, token);
						await Awaitable.MainThreadAsync();
						CompanyState state = Decode(payload, out long revision);
						_snapshotRevision = revision;
						_revisionLoaded = true;
						return (state, false);
					}
					catch (Exception primary) when (primary is FileNotFoundException or InvalidSaveDataException)
					{
						try
						{
							string payload = await _storage.ReadBackupAsync(Slot, token);
							await Awaitable.MainThreadAsync();
							CompanyState state = Decode(payload, out long revision);
							_snapshotRevision = revision;
							_revisionLoaded = true;
							_replaceInvalidPrimary = true;
							return (state, true);
						}
						catch (FileNotFoundException) when (primary is FileNotFoundException)
						{
							_revisionLoaded = true;
							return (null, false);
						}
						catch (Exception backup) when (backup is FileNotFoundException or InvalidSaveDataException)
						{
							throw new InvalidSaveDataException(
								"The company has no valid save copy.",
								new AggregateException(primary, backup)
							);
						}
					}
				}
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		public async Awaitable WriteAsync(CompanyState state, long revision, CancellationToken token = default)
		{
			if (state == null)
				throw new ArgumentNullException(nameof(state));
			if (revision < 1)
				throw new ArgumentOutOfRangeException(nameof(revision));
			ValidateFinanceForWrite(state);
			if (!_revisionLoaded)
				await LoadAsync(token);

			CompanyStateDto dto = CompanyStateDto.FromState(state);
			dto.SnapshotRevision = revision;
			string payload = _serializer.Serialize(dto);
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					token.ThrowIfCancellationRequested();
					token.ThrowIfCancellationRequested();
					if (revision <= _snapshotRevision)
						throw new InvalidOperationException("The company snapshot revision is stale.");

					if (_replaceInvalidPrimary)
					{
						await Awaitable.BackgroundThreadAsync();
						token.ThrowIfCancellationRequested();
						File.Delete(_primaryPath);
					}

					await _storage.WriteAsync(Slot, payload, token);
					_snapshotRevision = revision;
					_replaceInvalidPrimary = false;
				}
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		internal async Awaitable ReplaceWithNewCompanyAsync(CompanyState state, long revision, CancellationToken token)
		{
			ValidateFinanceForWrite(state);
			if (revision < 1)
				throw new ArgumentOutOfRangeException(nameof(revision));
			if (!_revisionLoaded)
				await LoadAsync(token);

			string candidateSlot = "reset-" + Guid.NewGuid().ToString("N");
			string candidatePath = Path.Combine(_directory, candidateSlot + ".json");
			CompanyStateDto dto = CompanyStateDto.FromState(state);
			dto.SnapshotRevision = revision;
			string payload = _serializer.Serialize(dto);
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					token.ThrowIfCancellationRequested();
					if (revision <= _snapshotRevision)
						throw new InvalidOperationException("The company snapshot revision is stale.");

					await _storage.WriteAsync(candidateSlot, payload, token);
					await Awaitable.BackgroundThreadAsync();
					token.ThrowIfCancellationRequested();

					// Keep the active company until the fresh snapshot is durable. Its backup must never restore erased progress.
					if (!File.Exists(_primaryPath))
						throw new FileNotFoundException("The active company save could not be replaced.", _primaryPath);

					File.Delete(_primaryPath + ".bak");
					File.Replace(candidatePath, _primaryPath, null);
					_snapshotRevision = revision;
					_replaceInvalidPrimary = false;
				}
			}
			finally
			{
				await Awaitable.BackgroundThreadAsync();
				try
				{
					File.Delete(candidatePath);
				}
				catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
				{
					Debug.LogWarning("Could not remove the unused company reset snapshot.");
				}
				finally
				{
					await Awaitable.MainThreadAsync();
				}
			}
		}

		internal CompanyState Copy(CompanyState state) =>
			_serializer.Deserialize<CompanyStateDto>(_serializer.Serialize(CompanyStateDto.FromState(state))).ToState();

		private CompanyState Decode(string payload, out long revision)
		{
			CompanyStateDto dto = _serializer.Deserialize<CompanyStateDto>(payload);
			if (dto == null)
				throw new InvalidSaveDataException("The company snapshot is empty.");
			revision = dto.SnapshotRevision;

			CompanyState state = dto.ToState();
			if (state.Schema > CompanySimulation.Schema)
				throw new NotSupportedException($"Save schema {state.Schema} requires a newer version of the game.");

			if (state.Schema < 1 ||
				state.GameSeconds < 0 ||
				state.UtcSeconds < 0 ||
				state.Finance == null ||
				state.Finance.Cash < 0 ||
				state.Finance.Debt < 0 ||
				state.Finance.Receipts < 0 ||
				state.Finance.Payments < 0 ||
				state.Reputation < 0 ||
				revision < 0 ||
				state.NextOrderId < 2 ||
				state.Orders == null ||
				state.Finance.Transactions == null)
				throw new InvalidSaveDataException("The company snapshot is invalid.");

			if (state.Schema == CompanySimulation.Schema && !FinanceSystem.IsValid(state.Finance))
				throw new InvalidSaveDataException("The finance snapshot is invalid.");

			HashSet<int> orderIds = new();
			foreach (OrderState order in state.Orders)
			{
				if (order == null ||
					order.Id <= 0 ||
					order.Id >= state.NextOrderId ||
					!orderIds.Add(order.Id) ||
					!Enum.IsDefined(typeof(OrderStage), order.Stage) || order.Stage > OrderStage.Cancelled ||
					order.DueAt < 0 ||
					order.Priority < 0 ||
					order.Priority > 2 ||
					order.RemainingWork < 0 ||
					(order.Stage is OrderStage.Research or OrderStage.Development or OrderStage.Verification) !=
					(order.RemainingWork > 0) ||
					!OrderCatalog.IsKnown(order.TemplateId))
					throw new InvalidSaveDataException("An order in the company snapshot is invalid.");
			}

			if (state.Schema >= 2)
				ValidateOffice(state);
			if (state.Schema >= 3)
				ValidateOperations(state);
			if (state.Schema >= 5)
				ValidateRandomCursors(state);
			if (state.Schema == CompanySimulation.Schema && (!Enum.IsDefined(typeof(CampaignChapter), state.Chapter)
				|| !CompanySimulation.DistrictUnlocked(state.SelectedDistrict, state.Chapter)
				|| state.PositivePeriods < 0 || state.PositivePeriods > 2 || state.CompletedMigrations < 0
				|| state.RestructuringEndsAt < 0 || state.RescueCooldownEndsAt < 0 ||
				state.RescuesThisCrisis < 0 || state.RescuesThisCrisis > 1000
				|| state.Orders.Any(order => order.Superseded && order.Stage != OrderStage.Released)))
				throw new InvalidSaveDataException("The campaign snapshot is invalid.");

			return state;
		}

		private static void ValidateFinanceForWrite(CompanyState state)
		{
			if (state == null)
				throw new ArgumentNullException(nameof(state));
			if (state.Schema == CompanySimulation.Schema && !FinanceSystem.IsValid(state.Finance))
				throw new InvalidSaveDataException("The finance snapshot is invalid.");
		}

		private static void ValidateRandomCursors(CompanyState state)
		{
			if (state.RandomCursors == null ||
				state.RandomCursors.Any(item => item == null || !Enum.IsDefined(typeof(RandomStream), item.Stream) || item.Cursor < 0) ||
				state.RandomCursors.Select(item => item.Stream).Distinct().Count() != state.RandomCursors.Count)
				throw new InvalidSaveDataException("The random stream cursors are invalid.");
		}

		private static void ValidateOperations(CompanyState state)
		{
			if (state.Notices == null || state.Notices.Count > 1 || state.Notices.Any(item => item == null)
				|| state.Operations == null || state.NextOperationId < 1 || state.NextEventAt < 0 || state.EventHistory < 0 || state.EventHistory > (state.Schema == 3 ? 7 : 1023)
				|| state.Modules.Any(item => item.Version < 1)
				|| state.Orders.Any(order => order.Pins == null || order.SupportBacklog < 0 || order.DeadlineBonus < 0
					|| order.Pins.Any(pin => pin == null || !state.Modules.Any(module => module.Capability == pin.Capability && module.Version == pin.Version))
					|| order.Pins.Select(pin => pin.Capability).Distinct().Count() != order.Pins.Count)
				|| state.Operations.Any(job => job == null || job.Id < 1 || job.Id >= state.NextOperationId || job.Remaining <= 0 || job.Reward < 0
					|| !state.Modules.Any(module => module.Capability == job.Capability && module.Version == job.Version)
					|| (job.ClientId != 0 && !state.Orders.Any(order => order.Id == job.ClientId && order.Stage == OrderStage.Released
						&& order.Pins.Any(pin => pin.Capability == job.Capability))))
				|| state.Operations.Select(job => job.Id).Distinct().Count() != state.Operations.Count
				|| (state.Notice != null && (!Enum.IsDefined(typeof(OfficeEventKind), state.Notice.Kind) || state.Notice.ExpiresAt <= state.GameSeconds
					|| (state.Notice.OrderId != 0 && !state.Orders.Any(order => order.Id == state.Notice.OrderId)))))
				throw new InvalidSaveDataException("The operations snapshot is invalid.");
		}

		private static void ValidateOffice(CompanyState state)
		{
			if (state.Furniture == null ||
				state.Employees == null ||
				state.Modules == null ||
				state.NextFurnitureId < 3 ||
				(state.Schema >= 6 && state.NextEmployeeId < 1) ||
				state.Furniture.Any(item =>
					item == null ||
					item.Id <= 0 ||
					item.Id >= state.NextFurnitureId ||
					item.PaidPrice < 0 ||
					item.PaidPrice > 650
				) ||
				state.Furniture.Select(item => item.Id).Distinct().Count() != state.Furniture.Count ||
				OfficeGrid.Validate(state.Furniture, state.Expanded) != PlacementIssue.Valid ||
				state.HasQaStand != state.Furniture.Any(item => item.Kind == FurnitureKind.QaStand))
				throw new InvalidSaveDataException("The office layout is invalid.");

			HashSet<int> workers = new();
			HashSet<int> desks = new();
			foreach (EmployeeState worker in state.Employees)
			{
				if (worker == null ||
					worker.Id <= 0 ||
					(state.Schema >= 6 && (worker.Id >= state.NextEmployeeId || !EmployeeCatalog.IsKnown(worker.DefinitionId))) ||
					(state.Schema < 6 && !EmployeeCatalog.IsKnown(worker.Id)) ||
					!workers.Add(worker.Id) ||
					!desks.Add(worker.DeskId) ||
					!state.Furniture.Any(item => item.Id == worker.DeskId && item.Kind == FurnitureKind.Desk) ||
					worker.Skill < 0 ||
					worker.Skill > 5 ||
					worker.TrainingEndsAt < 0 ||
					(worker.TrainingEndsAt != 0 && worker.TrainingEndsAt <= state.GameSeconds) ||
					(worker.OrderId != 0 && !state.Orders.Any(item => item.Id == worker.OrderId && item.Active)))
					throw new InvalidSaveDataException("An employee in the company snapshot is invalid.");
			}

			HashSet<(Capability, int)> modules = new();
			if (state.Modules.Any(item =>
					item == null ||
					item.Debt < 0 ||
					item.Debt > 100 ||
					!OrderCatalog.IsCapability(item.Capability) ||
					!modules.Add((item.Capability, state.Schema == 2 ? 1 : item.Version))
				) ||
				state.Orders.Any(item =>
					item.RecipeDebt < 0 ||
					item.RecipeDebt > 100 ||
					((item.ReusedModules | item.PlatformModules) & ~OrderCatalog.Requirements(item.TemplateId)) != 0
				))
				throw new InvalidSaveDataException("The module library is invalid.");
		}
	}
}