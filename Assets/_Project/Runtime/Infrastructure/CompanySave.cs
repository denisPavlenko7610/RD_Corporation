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
		private readonly OfficeGridDefinition _officeGrid;
		private readonly ContentRegistry _content;
		private readonly FileSaveStorage _storage;
		private readonly string _primaryPath;
		private readonly AsyncGate _operationGate = new();
		private readonly UnityJsonSaveSerializer _serializer = new();
		private bool _replaceInvalidPrimary;
		private bool _revisionLoaded;
		private long _snapshotRevision;

		internal long SnapshotRevision => _snapshotRevision;

		public CompanySave(string directory, OfficeGridDefinition officeGrid = null, ContentRegistry content = null)
		{
			_directory = Path.GetFullPath(directory);
			_officeGrid = officeGrid ?? OfficeGridDefinition.LegacyAndroid;
			_content = content;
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
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (revision < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(revision));
			}
			ValidateFinanceForWrite(state);
			if (!_revisionLoaded)
			{
				await LoadAsync(token);
			}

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
					{
						throw new InvalidOperationException("The company snapshot revision is stale.");
					}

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
			{
				throw new ArgumentOutOfRangeException(nameof(revision));
			}
			if (!_revisionLoaded)
			{
				await LoadAsync(token);
			}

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
					{
						throw new InvalidOperationException("The company snapshot revision is stale.");
					}

					await _storage.WriteAsync(candidateSlot, payload, token);
					await Awaitable.BackgroundThreadAsync();
					token.ThrowIfCancellationRequested();

					// Keep the active company until the fresh snapshot is durable. Its backup must never restore erased progress.
					if (!File.Exists(_primaryPath))
					{
						throw new FileNotFoundException("The active company save could not be replaced.", _primaryPath);
					}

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
			{
				throw new InvalidSaveDataException("The company snapshot is empty.");
			}
			revision = dto.SnapshotRevision;

			CompanyState state = dto.ToState();
			if (state.Schema > CompanySimulation.Schema)
			{
				throw new NotSupportedException($"Save schema {state.Schema} requires a newer version of the game.");
			}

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
			{
				throw new InvalidSaveDataException("The company snapshot is invalid.");
			}

			if (state.Schema >= CompanySimulation.WellbeingSchema && !FinanceSystem.IsValid(state.Finance))
			{
				throw new InvalidSaveDataException("The finance snapshot is invalid.");
			}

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
					order.QualityBonusBasisPoints < 0 || order.QualityBonusBasisPoints > 20000 ||
					(order.Stage is OrderStage.Research or OrderStage.Development or OrderStage.Verification) !=
					(order.RemainingWork > 0) ||
					!OrderCatalog.IsKnown(order.TemplateId))
				{
					throw new InvalidSaveDataException("An order in the company snapshot is invalid.");
				}
			}

			if (state.Schema >= CompanySimulation.Schema && !ProjectRules.IsValid(state, _content?.GameDesign))
			{
				throw new InvalidSaveDataException("The project snapshot is invalid.");
			}

			if (state.Schema >= 2)
			{
				ValidateOffice(state);
			}
			if (state.Schema >= 3)
			{
				ValidateOperations(state);
			}
			if (state.Schema >= 5)
			{
				ValidateRandomCursors(state);
			}
			if (state.Schema >= CompanySimulation.WellbeingSchema && (!Enum.IsDefined(typeof(CampaignChapter), state.Chapter)
				|| !CompanySimulation.DistrictUnlocked(state.SelectedDistrict, state.Chapter)
				|| state.PositivePeriods < 0 || state.PositivePeriods > 2 || state.CompletedMigrations < 0
				|| state.RestructuringEndsAt < 0 || state.RescueCooldownEndsAt < 0 ||
				(state.Schema >= CompanySimulation.WellbeingSchema && (state.CrunchEndsAt < 0 ||
					state.CrunchEndsAt > 0 && state.CrunchEndsAt <= state.GameSeconds)) ||
				state.RescuesThisCrisis < 0 || state.RescuesThisCrisis > 1000
				|| state.Orders.Any(order => order.Superseded && order.Stage != OrderStage.Released)))
			{
				throw new InvalidSaveDataException("The campaign snapshot is invalid.");
			}

			return state;
		}

		private void ValidateFinanceForWrite(CompanyState state)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (state.Schema >= CompanySimulation.WellbeingSchema && !FinanceSystem.IsValid(state.Finance))
			{
				throw new InvalidSaveDataException("The finance snapshot is invalid.");
			}
			if (state.Schema >= CompanySimulation.Schema && !ProjectRules.IsValid(state, _content?.GameDesign))
			{
				throw new InvalidSaveDataException("The project snapshot is invalid.");
			}
		}

		private static void ValidateRandomCursors(CompanyState state)
		{
			if (state.RandomCursors == null ||
				state.RandomCursors.Any(item => item == null || !Enum.IsDefined(typeof(RandomStream), item.Stream) || item.Cursor < 0) ||
				state.RandomCursors.Select(item => item.Stream).Distinct().Count() != state.RandomCursors.Count)
			{
				throw new InvalidSaveDataException("The random stream cursors are invalid.");
			}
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
			{
				throw new InvalidSaveDataException("The operations snapshot is invalid.");
			}
		}

		private void ValidateOffice(CompanyState state)
		{
			if (state.Furniture == null || state.StoredFurniture == null || state.Employees == null || state.Modules == null ||
				(state.Schema >= CompanySimulation.EmployeeMarketSchema && (state.Candidates == null || state.NextCandidateId < 1)))
			{
				throw new InvalidSaveDataException("The office layout is invalid.");
			}

			if (_content != null)
			{
				foreach (FurnitureState item in state.Furniture.Concat(state.StoredFurniture))
				{
					if (item != null && string.IsNullOrWhiteSpace(item.DefinitionId) &&
						CompanyBalance.TryGetFurnitureDefinitionId(item.Kind, out string definitionId) &&
						_content.TryGetFurniture(definitionId, out _))
					{
						item.DefinitionId = definitionId;
					}
				}
			}

			int maximumPaidPrice = 650;
			if (_content != null && _content.Furniture.Count > 0)
			{
				maximumPaidPrice = Math.Max(maximumPaidPrice, _content.Furniture.Max(item => item.Cost));
			}
			FurnitureState[] allFurniture = state.Furniture.Concat(state.StoredFurniture).ToArray();
			OfficeGridDefinition officeGrid = _officeGrid;
			if (!_officeGrid.IsLegacyAndroid && _content != null)
			{
				string officeId = string.IsNullOrWhiteSpace(state.OfficeId) ? "garage" : state.OfficeId;
				if (!_content.TryGetOffice(officeId, out OfficeContentDefinition office))
				{
					throw new InvalidSaveDataException("The selected office is invalid.");
				}

				officeGrid = new OfficeGridDefinition(office);
			}

			if (state.NextFurnitureId < 3 ||
				(state.Schema >= 6 && state.NextEmployeeId < 1) ||
				allFurniture.Any(item =>
					item == null ||
					item.Id <= 0 ||
					item.Id >= state.NextFurnitureId ||
					!Enum.IsDefined(typeof(FurnitureKind), item.Kind) ||
					item.Rotation < 0 || item.Rotation > 3 || item.X < 0 || item.Z < 0 ||
					item.PaidPrice < 0 ||
					item.PaidPrice > maximumPaidPrice ||
					(_content != null && (string.IsNullOrWhiteSpace(item.DefinitionId) || !_content.TryGetFurniture(item.DefinitionId, out _)))
				) ||
				allFurniture.Select(item => item.Id).Distinct().Count() != allFurniture.Length)
			{
				throw new InvalidSaveDataException("The office furniture inventory is invalid.");
			}

			if (state.HasQaStand != state.Furniture.Any(item => item.Kind == FurnitureKind.QaStand))
			{
				throw new InvalidSaveDataException("The office QA resource state is invalid.");
			}

			if (!IsValidFurnitureUndo(state))
			{
				throw new InvalidSaveDataException("The furniture undo snapshot is invalid.");
			}

			PlacementIssue layoutIssue = officeGrid.IsLegacyAndroid
				? OfficeGrid.Validate(state.Furniture, state.Expanded)
				: _content == null
					? OfficeGrid.Validate(state.Furniture, officeGrid)
					: OfficeGrid.Validate(state.Furniture, officeGrid, _content);
			long powerDraw = _content == null
				? 0
				: state.Furniture.Sum(item => _content.TryGetFurniture(item.DefinitionId, out FurnitureContentDefinition definition)
					? (long)definition.PowerDraw
					: long.MaxValue);
			if (layoutIssue != PlacementIssue.Valid || powerDraw > officeGrid.PowerCapacity)
			{
				throw new InvalidSaveDataException("The office layout is invalid.");
			}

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
					!allFurniture.Any(item => item.Id == worker.DeskId && OfficeGrid.IsWorkplace(item.Kind)) ||
					worker.Skill < 0 ||
					worker.Skill > 5 ||
					(state.Schema >= CompanySimulation.EmployeeMarketSchema && (string.IsNullOrWhiteSpace(worker.Name) ||
						string.IsNullOrWhiteSpace(worker.AvatarId) || !Enum.IsDefined(typeof(EmployeeRole), worker.Role) || worker.Salary < 0)) ||
					worker.TrainingEndsAt < 0 ||
					(worker.TrainingEndsAt != 0 && worker.TrainingEndsAt <= state.GameSeconds) ||
					worker.MentorId < 0 ||
					(state.Schema >= CompanySimulation.WellbeingSchema && (worker.Motivation < 0 || worker.Motivation > 100 ||
						worker.Fatigue < 0 || worker.Fatigue > 100 ||
						worker.Resting && worker.Fatigue == 0 ||
						worker.CrunchWorkedThisWeek && !worker.WorkedThisWeek)) ||
					(worker.OrderId != 0 && !state.Orders.Any(item => item.Id == worker.OrderId && item.Active)))
				{
					throw new InvalidSaveDataException("An employee in the company snapshot is invalid.");
				}
			}

			if (state.Schema >= CompanySimulation.EmployeeMarketSchema)
			{
				HashSet<int> candidates = new();
				foreach (EmployeeCandidateState candidate in state.Candidates)
				{
					if (candidate == null || candidate.Id <= 0 || candidate.Id >= state.NextCandidateId ||
						!candidates.Add(candidate.Id) || !EmployeeCatalog.IsKnown(candidate.DefinitionId) ||
						string.IsNullOrWhiteSpace(candidate.Name) || string.IsNullOrWhiteSpace(candidate.AvatarId) ||
						(state.Schema >= CompanySimulation.WellbeingSchema && !EmployeeCatalog.IsKnownTraitId(candidate.TraitId, _content)) ||
						!Enum.IsDefined(typeof(EmployeeRole), candidate.Role) || candidate.Skill < 1 || candidate.Skill > 5 ||
						candidate.Salary < 0 || candidate.Fee < 0)
					{
						throw new InvalidSaveDataException("A candidate in the company snapshot is invalid.");
					}
				}
			}

			if (state.Schema >= CompanySimulation.WellbeingSchema)
			{
				ValidateMentorship(state);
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
			{
				throw new InvalidSaveDataException("The module library is invalid.");
			}
		}

		private void ValidateMentorship(CompanyState state)
		{
			int capacityCost = _content == null ? 2000 : new CompanyBalance(_content).MentorCapacityCostBasisPoints;
			if (capacityCost is < 0 or > 10000 || state.Employees.Any(worker =>
				!EmployeeCatalog.IsKnownTraitId(worker.TraitId, _content) ||
				(worker.MentorId != 0 && (worker.MentorId == worker.Id || worker.TrainingEndsAt <= state.GameSeconds ||
					!state.Employees.Any(mentor => mentor.Id == worker.MentorId &&
						EmployeeCatalog.TraitIdOf(mentor) == "mentor" && mentor.TrainingEndsAt == 0)))))
			{
				throw new InvalidSaveDataException("The employee trait or mentorship state is invalid.");
			}

			if (state.Employees.Where(worker => worker.MentorId != 0).GroupBy(worker => worker.MentorId)
				.Any(group => (long)group.Count() * capacityCost > 10000))
			{
				throw new InvalidSaveDataException("The mentor capacity allocation is invalid.");
			}
		}

		private static bool IsValidFurnitureUndo(CompanyState state)
		{
			FurnitureUndoState undo = state.FurnitureUndo;
			if (undo == null)
			{
				return true;
			}

			if (!Enum.IsDefined(typeof(FurnitureUndoKind), undo.Kind) || !IsValidUndoItem(undo.After))
			{
				return false;
			}

			FurnitureState placed = state.Furniture.Find(item => item.Id == undo.After.Id);
			FurnitureState stored = state.StoredFurniture.Find(item => item.Id == undo.After.Id);
			return undo.Kind switch
			{
				FurnitureUndoKind.Build => !undo.HasBefore && placed != null && SameFurniture(placed, undo.After),
				FurnitureUndoKind.Move => undo.HasBefore && SameUndoIdentity(undo.Before, undo.After) && placed != null && SameFurniture(placed, undo.After),
				FurnitureUndoKind.Store => undo.HasBefore && SameUndoIdentity(undo.Before, undo.After) && stored != null && SameFurniture(stored, undo.After),
				FurnitureUndoKind.Place => undo.HasBefore && SameUndoIdentity(undo.Before, undo.After) && placed != null && SameFurniture(placed, undo.After),
				_ => false
			};
		}

		private static bool IsValidUndoItem(FurnitureState item) => item != null && item.Id > 0 &&
			Enum.IsDefined(typeof(FurnitureKind), item.Kind) && item.Rotation >= 0 && item.Rotation <= 3 &&
			item.X >= 0 && item.Z >= 0 && item.PaidPrice >= 0;

		private static bool SameUndoIdentity(FurnitureState before, FurnitureState after) =>
			IsValidUndoItem(before) && before.Id == after.Id && before.Kind == after.Kind &&
			before.DefinitionId == after.DefinitionId && before.PaidPrice == after.PaidPrice;

		private static bool SameFurniture(FurnitureState left, FurnitureState right) => left.Id == right.Id &&
			left.Kind == right.Kind && left.DefinitionId == right.DefinitionId && left.X == right.X && left.Z == right.Z &&
			left.Rotation == right.Rotation && left.PaidPrice == right.PaidPrice;
	}
}