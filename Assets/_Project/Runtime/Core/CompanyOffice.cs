using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed partial class CompanySimulation
	{
		public static void Upgrade(CompanyState state)
			=> Upgrade(state, RescueRules.Disabled, null);

		public static void Upgrade(CompanyState state, RescueRules rescueRules)
			=> Upgrade(state, rescueRules, null);

		public static void Upgrade(
			CompanyState state,
			RescueRules rescueRules,
			CompanyBalance balance,
			OfficeGridDefinition officeGrid = null
		)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (rescueRules == null)
			{
				throw new ArgumentNullException(nameof(rescueRules));
			}
			if (state.Schema >= Schema)
			{
				return;
			}

			state.Projects ??= new List<ProjectState>();
			state.Products ??= new List<ProductState>();
			state.NextProjectId = Math.Max(1, state.NextProjectId);
			state.NextProductId = Math.Max(1, state.NextProductId);
			if (state.Schema == Schema - 1)
			{
				state.Schema = Schema;
				return;
			}

			if (state.Schema == WellbeingSchema)
			{
				state.Schema = Schema;
				return;
			}

			if (state.Schema == FinanceSchema)
			{
				FinanceSystem.RebucketPeriods(state.Finance, balance?.SettlementPeriodSeconds ?? PeriodSeconds);
				state.RandomCursors ??= new List<RandomStreamCursor>();
				EmployeeCatalog.UpgradePeople(state, balance);
				new CompanySimulation(state, rescueRules, balance, officeGrid).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			if (state.Schema == WellbeingSchema - 1)
			{
				state.RandomCursors ??= new List<RandomStreamCursor>();
				EmployeeCatalog.UpgradePeople(state, balance);
				new CompanySimulation(state, rescueRules, balance, officeGrid).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			FinanceSystem.UpgradeLegacy(state.Finance, balance?.SettlementPeriodSeconds ?? PeriodSeconds);
			if (state.Schema is 4 or 5)
			{
				state.RandomCursors ??= new List<RandomStreamCursor>();
				UpgradeEmployeeIds(state);
				EmployeeCatalog.UpgradePeople(state, balance);
				new CompanySimulation(state, rescueRules, balance, officeGrid).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			if (state.Schema is not (1 or 2 or 3))
			{
				state.RandomCursors ??= new List<RandomStreamCursor>();
				EmployeeCatalog.UpgradePeople(state, balance);
				new CompanySimulation(state, rescueRules, balance, officeGrid).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			CompanySimulation simulation = new(state, rescueRules, balance, officeGrid);
			if (state.Schema == 1)
			{
				simulation.InitializeOffice(state.HasQaStand);
				foreach (OrderState order in state.Orders)
					order.Pins = new List<ModulePin>();
				foreach (OrderState order in state.Orders.Where(item => item.Stage == OrderStage.Released).OrderBy(item => item.Id))
					simulation.PublishModules(order);
			}
			else if (state.Schema == 2)
			{
				foreach (ModuleState module in state.Modules)
					module.Version = 1;

				foreach (OrderState order in state.Orders)
					order.Pins = simulation.CapabilitiesToPins(order.Stage == OrderStage.Released ? order.PlatformModules : order.ReusedModules);
			}

			if (state.Schema < 3)
			{
				state.Notices = new List<OfficeEvent>();
				state.NextOperationId = 1;
				state.Operations = new List<OfficeOperation>();
			}

			state.RandomCursors ??= new List<RandomStreamCursor>();
			UpgradeEmployeeIds(state);
			EmployeeCatalog.UpgradePeople(state, balance);
			simulation.UpgradeCampaign();
			simulation.UpgradeRescueState();

			state.Schema = Schema;
		}

		private void UpgradeRescueState()
		{
			if (!_rescueRules.Enabled)
			{
				return;
			}

			int[] rescueOrderIds = _state.Orders
				.Where(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Released)
				.Select(order => order.Id)
				.ToArray();
			long[] rescueReceipts = _state.Finance.Transactions
				.Where(entry => entry.Reason == CashReason.Release && rescueOrderIds.Contains(entry.ProjectId))
				.Select(entry => entry.At)
				.ToArray();
			_state.RescueCooldownEndsAt = rescueReceipts.Length == 0
				? 0
				: checked(rescueReceipts.Max() + _rescueRules.CooldownSeconds);
			_state.RestructuringEndsAt = 0;
			_state.RescuesThisCrisis = 0;
			if (!IsRescueCrisis())
			{
				return;
			}

			_state.RestructuringEndsAt = checked(_state.GameSeconds + _rescueRules.RestructuringSeconds);
			if (rescueReceipts.Length > 0 && rescueReceipts.Max() <= _state.GameSeconds &&
				_state.GameSeconds - rescueReceipts.Max() < _rescueRules.RestructuringSeconds)
			{
				_state.RescuesThisCrisis = _rescueRules.MaximumPerCrisis;
			}
		}

		private static void UpgradeEmployeeIds(CompanyState state)
		{
			state.Employees ??= new List<EmployeeState>();
			int highestId = 0;
			foreach (EmployeeState employee in state.Employees)
			{
				employee.DefinitionId = employee.DefinitionId == 0 ? employee.Id : employee.DefinitionId;
				highestId = Math.Max(highestId, employee.Id);
			}

			state.NextEmployeeId = Math.Max(state.NextEmployeeId, checked(highestId + 1));
		}

		private void InitializeOffice(bool hasQa)
		{
			_state.NextFurnitureId = 3;
			_state.NextEmployeeId = 3;
			_state.StoredFurniture = new List<FurnitureState>();
			_state.Furniture = new List<FurnitureState>
			{
				new() { Id = 1, Kind = FurnitureKind.Desk, DefinitionId = _balance?.FurnitureId(FurnitureKind.Desk), X = 1, Z = 4 },
				new() { Id = 2, Kind = FurnitureKind.Desk, DefinitionId = _balance?.FurnitureId(FurnitureKind.Desk), X = 3, Z = 4 }
			};
			_state.Employees = new List<EmployeeState>
			{
				new() { Id = 1, DefinitionId = 1, DeskId = 1 },
				new() { Id = 2, DefinitionId = 2, DeskId = 2 }
			};
			_state.Modules = new List<ModuleState>();
			if (hasQa)
			{
				_state.Furniture.Add(
					new FurnitureState
					{
						Id = _state.NextFurnitureId++, Kind = FurnitureKind.QaStand,
						DefinitionId = _balance?.FurnitureId(FurnitureKind.QaStand), X = 7, Z = 2,
						PaidPrice = QaStandCost
					}
				);
			}
		}

		public PlacementIssue PreviewPlacement(FurnitureKind kind, int x, int z, int rotation, int moveId = 0)
		{
			if (!Enum.IsDefined(typeof(FurnitureKind), kind))
			{
				return PlacementIssue.Outside;
			}

			FurnitureState item = moveId == 0
				? new FurnitureState { Kind = kind, DefinitionId = _balance?.FurnitureId(kind) }
				: _state.Furniture.Find(value => value.Id == moveId && value.Kind == kind);
			if (item == null)
			{
				return PlacementIssue.MissingItem;
			}

			return PreviewPlacement(item, x, z, rotation, moveId == 0, moveId, checkCost: moveId == 0);
		}

		public OfficeRelocationDraft CreateOfficeRelocationDraft(string targetOfficeId, long expectedRevision = 0)
		{
			if (_balance == null || _officeGrid.IsLegacyAndroid)
			{
				throw new InvalidOperationException("Office relocation requires a catalog-backed office.");
			}

			IEnumerable<OfficeRelocationFurniture> furniture = _state.Furniture
				.Select(item => new OfficeRelocationFurniture(item.Id, true, item.X, item.Z, item.Rotation))
				.Concat(_state.StoredFurniture.Select(item =>
					new OfficeRelocationFurniture(item.Id, false, item.X, item.Z, item.Rotation)));
			return new OfficeRelocationDraft(targetOfficeId, expectedRevision, furniture);
		}

		public OfficeRelocationPreview PreviewOfficeRelocation(OfficeRelocationDraft draft)
		{
			if (_balance == null || _officeGrid.IsLegacyAndroid)
			{
				return RelocationPreview(false, "office.relocation_unavailable");
			}

			if (draft == null || string.IsNullOrWhiteSpace(draft.TargetOfficeId) ||
				!_balance.Content.TryGetOffice(draft.TargetOfficeId, out OfficeContentDefinition target))
			{
				return RelocationPreview(false, "office.unknown", draft: draft);
			}

			if (string.Equals(_state.OfficeId, target.Id, StringComparison.Ordinal))
			{
				return RelocationPreview(false, "office.already_selected", target, draft: draft);
			}

			if (!IsOfficeUnlocked(target))
			{
				return RelocationPreview(false, "office.locked", target, draft: draft);
			}

			if (!TryBuildRelocationFurniture(draft, out List<FurnitureState> placed, out _, out PlacementIssue issue))
			{
				return RelocationPreview(false, "office.relocation_layout_invalid", target, issue, draft, placed);
			}

			if (_state.Employees.Count > target.Capacity)
			{
				return RelocationPreview(false, "office.capacity_exceeded", target, draft: draft, placed: placed);
			}

			OfficeGridDefinition targetGrid = new(target);
			if (!HasPowerCapacity(placed, targetGrid))
			{
				return RelocationPreview(false, "office.insufficient_power", target,
					PlacementIssue.InsufficientPower, draft, placed);
			}

			if (!FinanceSystem.CanSpend(_state.Finance, target.MoveCost))
			{
				return RelocationPreview(false, "company.insufficient_funds", target,
					PlacementIssue.Unaffordable, draft, placed);
			}

			return RelocationPreview(true, null, target, draft: draft, placed: placed);
		}

		internal CommandResult RelocateOfficeForCommand(OfficeRelocationDraft draft)
		{
			OfficeRelocationPreview preview = PreviewOfficeRelocation(draft);
			if (!preview.IsValid)
			{
				return CommandResult.Rejected(preview.ErrorCode);
			}

			_balance.Content.TryGetOffice(draft.TargetOfficeId, out OfficeContentDefinition target);
			if (!TryBuildRelocationFurniture(draft, out List<FurnitureState> placed,
				out List<FurnitureState> stored, out _))
			{
				return CommandResult.Rejected("office.relocation_layout_invalid");
			}

			Spend(target.MoveCost, CashReason.OfficeMove);
			_state.OfficeId = target.Id;
			_state.Furniture = placed;
			_state.StoredFurniture = stored;
			_state.HasQaStand = placed.Any(item => item.Kind == FurnitureKind.QaStand);
			_state.FurnitureUndo = null;
			_officeGrid = new OfficeGridDefinition(target);
			RefreshRescueOffer();
			return CommandResult.Success();
		}

		private bool IsOfficeUnlocked(OfficeContentDefinition office) =>
			_state.Reputation >= office.MinimumReputation && IsMinimumEraUnlocked(office.MinimumEraId);

		private bool IsMinimumEraUnlocked(string minimumEraId) => minimumEraId switch
			{
				"indie" => true,
				"professional" => _state.Chapter >= CampaignChapter.ProductStudio,
				"ai" => _state.Chapter >= CampaignChapter.DistrictPlatform,
				"hybrid" => _state.Chapter >= CampaignChapter.Complete,
				_ => false
			};

		private bool TryBuildRelocationFurniture(
			OfficeRelocationDraft draft,
			out List<FurnitureState> placed,
			out List<FurnitureState> stored,
			out PlacementIssue issue
		)
		{
			placed = new List<FurnitureState>();
			stored = new List<FurnitureState>();
			issue = PlacementIssue.UnknownDefinition;
			Dictionary<int, FurnitureState> property = new();
			foreach (FurnitureState item in _state.Furniture.Concat(_state.StoredFurniture))
			{
				if (item == null || item.Id <= 0 || !property.TryAdd(item.Id, item))
				{
					return false;
				}
			}

			if (draft.Items.Count != property.Count)
			{
				return false;
			}

			HashSet<int> seen = new();
			foreach (OfficeRelocationFurniture item in draft.Items)
			{
				if (item == null || !seen.Add(item.FurnitureId) || !property.TryGetValue(item.FurnitureId, out FurnitureState source))
				{
					return false;
				}

				FurnitureState copy = CopyFurniture(source);
				if (item.IsPlaced)
				{
					copy.X = item.X;
					copy.Z = item.Z;
					copy.Rotation = item.Rotation;
					placed.Add(copy);
				}
				else
				{
					stored.Add(copy);
				}
			}

			if (seen.Count != property.Count)
			{
				return false;
			}

			issue = OfficeGrid.Validate(placed, new OfficeGridDefinition(_balance.GetOffice(draft.TargetOfficeId)), _balance.Content);
			return issue == PlacementIssue.Valid;
		}

		private OfficeRelocationPreview RelocationPreview(
			bool isValid,
			string errorCode,
			OfficeContentDefinition target = null,
			PlacementIssue issue = PlacementIssue.Valid,
			OfficeRelocationDraft draft = null,
			IReadOnlyList<FurnitureState> placed = null
		)
		{
			IReadOnlyList<FurnitureState> placement = placed ?? _state.Furniture;
			int placedCount = draft == null ? placement.Count : draft.Items.Count(item => item.IsPlaced);
			int inventoryCount = draft == null ? _state.StoredFurniture.Count : draft.Items.Count(item => !item.IsPlaced);
			int[] employeesWithoutDesk = _state.Employees
				.Where(worker => !placement.Any(item => item.Id == worker.DeskId && OfficeGrid.IsWorkplace(item.Kind)))
				.Select(worker => worker.Id)
				.ToArray();
			long powerDraw = _balance == null ? 0 : GetFurniturePowerDraw(placement);
			string actionTarget = RelocationActionTarget(errorCode);
			if (actionTarget == null && employeesWithoutDesk.Length > 0)
			{
				actionTarget = "team";
			}

			return new OfficeRelocationPreview(
				isValid,
				errorCode,
				target?.MoveCost ?? 0,
				MonthlyRentCost,
				target?.MonthlyCost ?? 0,
				_state.Employees.Count,
				target?.Capacity ?? 0,
				issue,
				OfficeCapacity,
				OfficePowerCapacity,
				placedCount,
				inventoryCount,
				powerDraw,
				target?.PowerCapacity ?? 0,
				actionTarget,
				_state.OfficeId,
				target?.Id ?? draft?.TargetOfficeId,
				employeesWithoutDesk
			);
		}

		private long GetFurniturePowerDraw(IReadOnlyList<FurnitureState> layout)
		{
			long powerDraw = 0;
			foreach (FurnitureState item in layout)
			{
				if (!_balance.Content.TryGetFurniture(item.DefinitionId, out FurnitureContentDefinition definition))
				{
					return -1;
				}

				powerDraw = checked(powerDraw + definition.PowerDraw);
			}

			return powerDraw;
		}

		private static string RelocationActionTarget(string errorCode) => errorCode switch
		{
			"office.unknown" or "office.already_selected" or "office.relocation_unavailable" => "office",
			"office.locked" => "office",
			"office.capacity_exceeded" => "team",
			"company.insufficient_funds" => "finance",
			"office.relocation_layout_invalid" or "office.insufficient_power" => "build",
			_ => null
		};

		private bool HasInstalledDesk(EmployeeState worker) => worker != null &&
			_state.Furniture.Any(item => item.Id == worker.DeskId && OfficeGrid.IsWorkplace(item.Kind));

		public PlacementIssue PreviewStoredPlacement(int id, int x, int z, int rotation)
		{
			FurnitureState item = _state.StoredFurniture.Find(value => value.Id == id);
			return item == null
				? PlacementIssue.MissingItem
				: PreviewPlacement(item, x, z, rotation, false, 0, checkCost: false);
		}

		private PlacementIssue PreviewPlacement(
			FurnitureState item,
			int x,
			int z,
			int rotation,
			bool checkUnlock,
			int moveId,
			bool checkCost
		)
		{
			if (!UsesFurnitureDefinitions && !OfficeGrid.IsLegacyKind(item.Kind))
			{
				return PlacementIssue.UnknownDefinition;
			}

			if (checkUnlock)
			{
				if (_officeGrid.IsLegacyAndroid && !DistrictUnlocked(OfficeGrid.FurnitureDistrict(item.Kind), _state.Chapter))
				{
					return PlacementIssue.Locked;
				}

				if (!_officeGrid.IsLegacyAndroid && _balance != null)
				{
					if (!_balance.TryGetFurniture(item.Kind, out FurnitureContentDefinition definition))
					{
						return PlacementIssue.UnknownDefinition;
					}

					if (!IsFurnitureEraUnlocked(definition))
					{
						return PlacementIssue.Locked;
					}
				}
			}

			List<FurnitureState> plan = _state.Furniture.Where(value => value.Id != moveId).ToList();
			FurnitureState candidate = CopyFurniture(item);
			candidate.X = x;
			candidate.Z = z;
			candidate.Rotation = rotation;
			plan.Add(candidate);
			PlacementIssue issue = _officeGrid.IsLegacyAndroid
				? OfficeGrid.Validate(plan, _state.Expanded)
				: _balance == null
					? OfficeGrid.Validate(plan, _officeGrid)
					: OfficeGrid.Validate(plan, _officeGrid, _balance.Content);

			if (issue != PlacementIssue.Valid)
			{
				return issue;
			}

			if (!_officeGrid.IsLegacyAndroid && _balance != null && !HasPowerCapacity(plan))
			{
				return PlacementIssue.InsufficientPower;
			}

			return checkCost && !FinanceSystem.CanSpend(_state.Finance, FurniturePrice(item.Kind))
				? PlacementIssue.Unaffordable
				: PlacementIssue.Valid;
		}

		public bool UsesFurnitureDefinitions => _balance != null && !_officeGrid.IsLegacyAndroid;

		// The definition that placement validation uses for this kind, or null on the catalog-less legacy path.
		public FurnitureContentDefinition FurnitureDefinition(FurnitureKind kind) =>
			UsesFurnitureDefinitions && _balance.TryGetFurniture(kind, out FurnitureContentDefinition definition)
				? definition
				: null;

		public IReadOnlyList<FurnitureEffectContentDefinition> FurnitureEffects(FurnitureKind kind)
		{
			FurnitureContentDefinition definition = FurnitureDefinition(kind);
			if (definition == null)
			{
				return Array.Empty<FurnitureEffectContentDefinition>();
			}

			return _balance.Content.FurnitureEffects.Where(effect => effect.FurnitureId == definition.Id).ToArray();
		}

		// Mirrors the unlock check of PreviewPlacement so the catalog never offers an item the command rejects as locked.
		public bool FurnitureAvailable(FurnitureKind kind)
		{
			if (!UsesFurnitureDefinitions)
			{
				return OfficeGrid.IsLegacyKind(kind) && DistrictUnlocked(OfficeGrid.FurnitureDistrict(kind), _state.Chapter);
			}

			FurnitureContentDefinition definition = FurnitureDefinition(kind);
			return definition != null && IsFurnitureEraUnlocked(definition);
		}

		public (int Width, int Depth, GridCell? Approach) FurnitureFootprint(FurnitureState item) =>
			OfficeGrid.Footprint(item, item == null ? null : FurnitureDefinition(item.Kind));

		private bool IsFurnitureEraUnlocked(FurnitureContentDefinition definition) =>
			IsMinimumEraUnlocked(definition.MinimumEraId);

		private bool HasPowerCapacity(IReadOnlyList<FurnitureState> layout)
			=> HasPowerCapacity(layout, _officeGrid);

		private bool HasPowerCapacity(IReadOnlyList<FurnitureState> layout, OfficeGridDefinition officeGrid)
		{
			long powerDraw = 0;
			foreach (FurnitureState placed in layout)
			{
				if (!_balance.Content.TryGetFurniture(placed.DefinitionId, out FurnitureContentDefinition definition))
				{
					return false;
				}

				powerDraw += definition.PowerDraw;
				if (powerDraw > officeGrid.PowerCapacity)
				{
					return false;
				}
			}

			return true;
		}

		public bool Build(FurnitureKind kind, int x, int z, int rotation)
		{
			if (PreviewPlacement(kind, x, z, rotation) != PlacementIssue.Valid ||
				_state.NextFurnitureId <= 0 || _state.Furniture.Concat(_state.StoredFurniture).Any(item => item.Id >= _state.NextFurnitureId))
			{
				return false;
			}

			int id = _state.NextFurnitureId;
			int nextId;
			try
			{
				nextId = checked(id + 1);
			}
			catch (OverflowException)
			{
				return false;
			}

			int price = FurniturePrice(kind);
			FurnitureState placed = new()
			{
				Id = id,
				Kind = kind,
				DefinitionId = _balance?.FurnitureId(kind),
				X = x,
				Z = z,
				Rotation = rotation,
				PaidPrice = price
			};

			Spend(price, CashReason.Equipment);
			_state.FurnitureUndo = null;
			_state.Furniture.Add(placed);
			_state.NextFurnitureId = nextId;
			_state.HasQaStand |= kind == FurnitureKind.QaStand;
			RefreshRescueOffer();
			return true;
		}

		internal bool BuildForCommand(FurnitureKind kind, int x, int z, int rotation)
		{
			if (!Build(kind, x, z, rotation))
			{
				return false;
			}

			FurnitureState placed = _state.Furniture[^1];
			_state.FurnitureUndo = new FurnitureUndoState
			{
				Kind = FurnitureUndoKind.Build,
				After = CopyFurniture(placed)
			};
			return true;
		}

		public bool MoveFurniture(int id, int x, int z, int rotation)
		{
			FurnitureState item = _state.Furniture.Find(value => value.Id == id);
			if (item == null || PreviewPlacement(item.Kind, x, z, rotation, id) != PlacementIssue.Valid)
			{
				return false;
			}

			_state.FurnitureUndo = null;
			item.X = x;
			item.Z = z;
			item.Rotation = rotation;
			return true;
		}

		internal bool MoveFurnitureForCommand(int id, int x, int z, int rotation)
		{
			FurnitureState item = _state.Furniture.Find(value => value.Id == id);
			if (item == null)
			{
				return false;
			}

			FurnitureState before = CopyFurniture(item);
			if (!MoveFurniture(id, x, z, rotation))
			{
				return false;
			}

			_state.FurnitureUndo = new FurnitureUndoState
			{
				Kind = FurnitureUndoKind.Move,
				HasBefore = true,
				Before = before,
				After = CopyFurniture(item)
			};
			return true;
		}

		public PlacementIssue StoreFurniture(int id, bool confirmActiveResourceShutdown = false)
		{
			FurnitureState item = _state.Furniture.Find(value => value.Id == id);
			if (item == null)
			{
				return PlacementIssue.MissingItem;
			}

			PlacementIssue removalIssue = FurnitureRemovalIssue(item, confirmActiveResourceShutdown);
			if (removalIssue != PlacementIssue.Valid)
			{
				return removalIssue;
			}

			FurnitureState before = CopyFurniture(item);
			_state.FurnitureUndo = null;
			_state.Furniture.Remove(item);
			_state.StoredFurniture.Add(item);
			_state.HasQaStand = _state.Furniture.Any(value => value.Kind == FurnitureKind.QaStand);
			_state.FurnitureUndo = new FurnitureUndoState
			{
				Kind = FurnitureUndoKind.Store,
				HasBefore = true,
				Before = before,
				After = CopyFurniture(item)
			};
			return PlacementIssue.Valid;
		}

		public bool PlaceStoredFurniture(int id, int x, int z, int rotation)
		{
			FurnitureState item = _state.StoredFurniture.Find(value => value.Id == id);
			if (item == null || PreviewStoredPlacement(id, x, z, rotation) != PlacementIssue.Valid)
			{
				return false;
			}

			_state.FurnitureUndo = null;
			_state.StoredFurniture.Remove(item);
			item.X = x;
			item.Z = z;
			item.Rotation = rotation;
			_state.Furniture.Add(item);
			_state.HasQaStand |= item.Kind == FurnitureKind.QaStand;
			return true;
		}

		internal bool PlaceStoredFurnitureForCommand(int id, int x, int z, int rotation)
		{
			FurnitureState item = _state.StoredFurniture.Find(value => value.Id == id);
			if (item == null)
			{
				return false;
			}

			FurnitureState before = CopyFurniture(item);
			if (!PlaceStoredFurniture(id, x, z, rotation))
			{
				return false;
			}

			FurnitureState placed = _state.Furniture.Find(value => value.Id == id);
			_state.FurnitureUndo = new FurnitureUndoState
			{
				Kind = FurnitureUndoKind.Place,
				HasBefore = true,
				Before = before,
				After = CopyFurniture(placed)
			};
			return true;
		}

		public bool SellFurniture(int id, bool confirmActiveResourceShutdown = false)
		{
			FurnitureState item = _state.Furniture.Find(value => value.Id == id);
			if (item == null || FurnitureRemovalIssue(item, confirmActiveResourceShutdown) != PlacementIssue.Valid)
			{
				return false;
			}

			int saleValue = FurnitureSaleValue(item.PaidPrice);
			if (!FinanceSystem.CanReceive(_state.Finance, saleValue, CashReason.FurnitureSale, 0, _state.GameSeconds,
				SettlementPeriodSeconds, DebtRepaymentBasisPoints))
			{
				return false;
			}

			Receive(saleValue, CashReason.FurnitureSale, 0);
			_state.FurnitureUndo = null;
			_state.Furniture.Remove(item);
			_state.HasQaStand = _state.Furniture.Any(value => value.Kind == FurnitureKind.QaStand);
			RefreshRescueOffer();
			return true;
		}

		internal bool UndoFurniture()
		{
			FurnitureUndoState undo = _state.FurnitureUndo;
			if (undo == null || !Enum.IsDefined(typeof(FurnitureUndoKind), undo.Kind) || undo.After == null)
			{
				return false;
			}

			FurnitureState current = undo.Kind == FurnitureUndoKind.Store
				? _state.StoredFurniture.Find(value => value.Id == undo.After.Id)
				: _state.Furniture.Find(value => value.Id == undo.After.Id);
			if (current == null || !SameFurniture(current, undo.After))
			{
				return false;
			}

			switch (undo.Kind)
			{
				case FurnitureUndoKind.Build:
					int refund = current.PaidPrice;
					if (!FinanceSystem.CanReceive(_state.Finance, refund, CashReason.FurnitureUndo, 0, _state.GameSeconds,
						SettlementPeriodSeconds, debtRepaymentBasisPoints: 0))
					{
						return false;
					}

					FinanceSystem.Receive(_state.Finance, refund, CashReason.FurnitureUndo, 0, _state.GameSeconds,
						SettlementPeriodSeconds, debtRepaymentBasisPoints: 0);
					_state.Furniture.Remove(current);
					_state.HasQaStand = _state.Furniture.Any(value => value.Kind == FurnitureKind.QaStand);
					break;
				case FurnitureUndoKind.Move:
					if (undo.Before == null || PreviewPlacement(undo.Before.Kind, undo.Before.X, undo.Before.Z,
						undo.Before.Rotation, undo.Before.Id) != PlacementIssue.Valid)
					{
						return false;
					}

					RestoreFurniture(current, undo.Before);
					break;
				case FurnitureUndoKind.Store:
					if (undo.Before == null || PreviewStoredPlacement(current.Id, undo.Before.X, undo.Before.Z,
						undo.Before.Rotation) != PlacementIssue.Valid)
					{
						return false;
					}

					_state.StoredFurniture.Remove(current);
					RestoreFurniture(current, undo.Before);
					_state.Furniture.Add(current);
					_state.HasQaStand |= current.Kind == FurnitureKind.QaStand;
					break;
				case FurnitureUndoKind.Place:
					if (FurnitureRemovalIssue(current) != PlacementIssue.Valid)
					{
						return false;
					}

					_state.Furniture.Remove(current);
					RestoreFurniture(current, undo.Before);
					_state.StoredFurniture.Add(current);
					_state.HasQaStand = _state.Furniture.Any(value => value.Kind == FurnitureKind.QaStand);
					break;
				default:
					return false;
			}

			_state.FurnitureUndo = null;
			return true;
		}

		private PlacementIssue FurnitureRemovalIssue(FurnitureState item, bool confirmActiveResourceShutdown = false)
		{
			if (_state.Employees.Any(worker => worker.DeskId == item.Id))
			{
				return PlacementIssue.AssignedDesk;
			}

			if (item.Kind == FurnitureKind.QaStand && _state.Furniture.Count(value => value.Kind == FurnitureKind.QaStand) == 1 &&
				_state.Orders.Any(order => order.Active && order.Stage == OrderStage.Verification) && !confirmActiveResourceShutdown)
			{
				return PlacementIssue.InUse;
			}

			return PlacementIssue.Valid;
		}

		private static FurnitureState CopyFurniture(FurnitureState item) => new()
		{
			Id = item.Id,
			Kind = item.Kind,
			DefinitionId = item.DefinitionId,
			X = item.X,
			Z = item.Z,
			Rotation = item.Rotation,
			PaidPrice = item.PaidPrice
		};

		private static bool SameFurniture(FurnitureState left, FurnitureState right) => left.Id == right.Id &&
			left.Kind == right.Kind && left.DefinitionId == right.DefinitionId && left.X == right.X && left.Z == right.Z &&
			left.Rotation == right.Rotation && left.PaidPrice == right.PaidPrice;

		private static void RestoreFurniture(FurnitureState target, FurnitureState source)
		{
			target.Kind = source.Kind;
			target.DefinitionId = source.DefinitionId;
			target.X = source.X;
			target.Z = source.Z;
			target.Rotation = source.Rotation;
			target.PaidPrice = source.PaidPrice;
		}

		public bool Hire(int employeeId)
		{
			if (!EmployeeCatalog.IsKnown(employeeId) || _state.Employees.Any(worker => worker.DefinitionId == employeeId))
			{
				return false;
			}

			EmployeeDefinition candidate = EmployeeCatalog.Get(employeeId);
			FurnitureState desk = _state.Furniture.Find(item =>
				OfficeGrid.IsWorkplace(item.Kind) && !_state.Employees.Any(worker => worker.DeskId == item.Id)
			);
			int nextEmployeeId;
			try
			{
				nextEmployeeId = checked(_state.NextEmployeeId + 1);
			}
			catch (OverflowException)
			{
				return false;
			}

			if (_state.NextEmployeeId <= 0 || _state.Employees.Any(worker => worker.Id >= _state.NextEmployeeId) ||
				desk == null || !FinanceSystem.CanSpend(_state.Finance, candidate.Fee) ||
				!EmployeeCatalog.CanRecruit(candidate, _state.Chapter))
			{
				return false;
			}

			Spend(candidate.Fee, CashReason.Hire);
			_state.Employees.Add(new EmployeeState
			{
				Id = _state.NextEmployeeId, DefinitionId = employeeId, DeskId = desk.Id,
				Name = "Employee " + _state.NextEmployeeId,
				AvatarId = "avatar_" + (_state.NextEmployeeId % 6 + 1),
				TraitId = EmployeeCatalog.TraitIdOf(candidate.Trait),
				Role = candidate.Role,
				Skill = candidate.Skill,
				Salary = candidate.Salary,
				Motivation = _balance?.StartingMotivation ?? 80,
				Fatigue = _balance?.StartingFatigue ?? 0,
				SupportDuty = candidate.Role == EmployeeRole.SupportSpecialist
			});
			_state.NextEmployeeId = nextEmployeeId;
			return true;
		}

		public bool HireCandidate(int candidateId)
		{
			EmployeeCandidateState candidate = _state.Candidates.Find(item => item.Id == candidateId);
			FurnitureState desk = _state.Furniture.Find(item =>
				OfficeGrid.IsWorkplace(item.Kind) && !_state.Employees.Any(worker => worker.DeskId == item.Id)
			);
			if (candidate == null || desk == null || !EmployeeCatalog.CanRecruit(candidate.Role, _state.Chapter) ||
				!FinanceSystem.CanSpend(_state.Finance, candidate.Fee) || _state.NextEmployeeId <= 0 ||
				_state.Employees.Any(worker => worker.Id >= _state.NextEmployeeId))
			{
				return false;
			}

			int nextEmployeeId;
			try
			{
				nextEmployeeId = checked(_state.NextEmployeeId + 1);
			}
			catch (OverflowException)
			{
				return false;
			}

			Spend(candidate.Fee, CashReason.Hire);
			_state.Employees.Add(new EmployeeState
			{
				Id = _state.NextEmployeeId,
				DefinitionId = candidate.DefinitionId,
				DeskId = desk.Id,
				Name = candidate.Name,
				AvatarId = candidate.AvatarId,
				TraitId = candidate.TraitId,
				Role = candidate.Role,
				Skill = candidate.Skill,
				Salary = candidate.Salary,
				Motivation = _balance?.StartingMotivation ?? 80,
				Fatigue = _balance?.StartingFatigue ?? 0,
				SupportDuty = candidate.Role == EmployeeRole.SupportSpecialist
			});
			_state.NextEmployeeId = nextEmployeeId;
			_state.Candidates.Remove(candidate);
			return true;
		}

		public bool Dismiss(int employeeId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null)
			{
				return false;
			}

			Charge(MonthlySalary(worker), CashReason.DismissalCompensation);
			foreach (EmployeeState trainee in _state.Employees.Where(item => item.MentorId == employeeId))
				trainee.MentorId = 0;

			return _state.Employees.Remove(worker);
		}

		public bool Assign(int employeeId, int orderId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			OrderState order = Find(orderId);
			if (worker == null || (orderId != 0 && (order == null || !order.Active || EmployeeCatalog.RoleOf(worker) == EmployeeRole.SupportSpecialist)))
			{
				return false;
			}

			worker.OrderId = orderId;
			worker.SupportDuty = false;
			return true;
		}

		public bool Train(int employeeId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null || worker.TrainingEndsAt != 0 || worker.Resting || EmployeeCatalog.SkillOf(worker) >= 5 ||
				_state.Employees.Any(item => item.MentorId == employeeId && item.TrainingEndsAt > _state.GameSeconds))
			{
				return false;
			}

			int price = EmployeeCatalog.TrainingPrice(worker);
			if (!FinanceSystem.CanSpend(_state.Finance, price))
			{
				return false;
			}

			FurnitureState desk = _state.Furniture.Find(item => item.Id == worker.DeskId);
			Dictionary<(int, int), int> nearby = desk == null
				? new Dictionary<(int, int), int>()
				: Nearby(desk, _state.Furniture, 2);
			List<(EmployeeState Worker, int Distance)> nearbyMentors = new();
			foreach (EmployeeState candidate in _state.Employees)
			{
				if (candidate.Id == employeeId || candidate.TrainingEndsAt != 0 ||
					EmployeeCatalog.TraitIdOf(candidate) != "mentor" ||
					MentorCapacityUsedBasisPoints(candidate.Id) + MentorCapacityCostBasisPoints > 10000)
				{
					continue;
				}

				FurnitureState mentorDesk = _state.Furniture.Find(item => item.Id == candidate.DeskId);
				if (mentorDesk != null && IsNearby(nearby, mentorDesk, out int distance) && distance <= 2)
				{
					nearbyMentors.Add((candidate, distance));
				}
			}

			EmployeeState mentor = nearbyMentors.OrderBy(item => item.Distance).ThenBy(item => item.Worker.Id)
				.Select(item => item.Worker).FirstOrDefault();
			TraitContentDefinition mentorTrait = mentor == null ? null : EmployeeCatalog.TraitOf(mentor, _balance?.Content);
			int trainingSpeedBonus = mentor == null ? 0 : mentorTrait == null
				? MentorTrainingSpeedBasisPoints
				: mentorTrait.EffectType == TraitEffectType.TrainingSpeed ? mentorTrait.AmountBasisPoints : 0;
			long trainingEndsAt;
			try
			{
				trainingEndsAt = checked(_state.GameSeconds + TrainingDurationSeconds(trainingSpeedBonus));
			}
			catch (OverflowException)
			{
				return false;
			}

			Spend(price, CashReason.Training);
			worker.MentorId = mentor?.Id ?? 0;
			worker.TrainingEndsAt = trainingEndsAt;
			return true;
		}

		public bool ChangeDesk(int employeeId, int deskId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null ||
				!_state.Furniture.Any(item => item.Id == deskId && OfficeGrid.IsWorkplace(item.Kind)) ||
				_state.Employees.Any(item => item.Id != employeeId && item.DeskId == deskId))
			{
				return false;
			}

			worker.DeskId = deskId;
			return true;
		}

		public bool RebuildRecipe(int orderId)
		{
			OrderState order = Find(orderId);
			if (order == null || order.Stage != OrderStage.Rework || order.ReusedModules == Capability.None)
			{
				return false;
			}

			order.RemainingWork = OrderCatalog.WorkSaved(order.TemplateId, order.ReusedModules);
			order.ReusedModules = Capability.None;
			order.Pins.Clear();
			order.RecipeDebt = 5;
			order.Rush = false;
			order.Stage = OrderStage.Development;
			return true;
		}

		public RecipePreview PreviewRecipe(int templateId, bool rush, bool reuse)
		{
			OrderDefinition definition = OrderCatalog.Get(templateId);
			Capability required = OrderCatalog.Requirements(templateId);
			Capability reused = Capability.None;
			int debt = 0;
			int count = 0;
			foreach (Capability capability in Capabilities(required))
			{
				ModuleState module = reuse ? LatestModule(capability) : null;
				if (module != null)
				{
					reused |= capability;
				}

				debt += module?.Debt ?? 5;
				count++;
			}

			int average = count == 0 ? 0 : (debt + count - 1) / count;
			int saved = OrderCatalog.WorkSaved(templateId, reused);
			return new RecipePreview(
				required,
				reused,
				definition.DevelopmentUnits * 6000 - saved,
				saved,
				average,
				Quality(definition, rush, average)
			);
		}

		private void PublishModules(OrderState order)
		{
			foreach (Capability capability in Capabilities(OrderCatalog.Requirements(order.TemplateId)))
			{
				ModulePin pin = order.Pins.Find(item => item.Capability == capability);
				ModuleState module = pin == null ? LatestModule(capability) : FindVersion(pin);
				if (module == null)
				{
					module = new ModuleState { Capability = capability, Debt = 5 };
					_state.Modules.Add(module);
				}
				else if (pin == null)
				{
					continue;
				}

				if (pin == null)
				{
					order.Pins.Add(new ModulePin { Capability = capability, Version = module.Version });
				}

				order.PlatformModules |= capability;
				if (order.Rush)
				{
					module.Debt = Math.Min(100, module.Debt + (order.QualitySpecialist ? 10 : 15));
				}
			}
		}

		private List<ModulePin> CapabilitiesToPins(Capability mask) => Capabilities(mask)
			.Where(item => LatestModule(item) != null).Select(item => new ModulePin { Capability = item, Version = 1 }).ToList();

		private static IEnumerable<Capability> Capabilities(Capability mask)
		{
			for (int bit = (int)Capability.Slots; bit <= (int)Capability.Sync; bit *= 2)
			{
				if (((Capability)bit & mask) != 0)
				{
					yield return (Capability)bit;
				}
			}
		}

		private static int Quality(OrderDefinition definition, bool rush, int debt) => Math.Clamp(
			(rush ? 75 : 85) - definition.Complexity - (debt * 2 + 4) / 5,
			0,
			100
		);

		private EmployeeState FindEmployee(int id) => _state.Employees.Find(item => item.Id == id);

		private void ClearAssignments(int orderId)
		{
			foreach (EmployeeState worker in _state.Employees)
			{
				if (worker.OrderId == orderId)
				{
					worker.OrderId = 0;
				}
			}
		}

		private IEnumerable<EmployeeState> EligibleWorkers(OrderState order) => _state.Employees.Where(worker =>
			worker.TrainingEndsAt == 0 && !worker.Resting && !worker.SupportDuty &&
			HasInstalledDesk(worker) &&
			(worker.OrderId == 0 || worker.OrderId == order.Id) &&
				EmployeeCatalog.RolePercent(EmployeeCatalog.RoleOf(worker), order.Stage, _balance?.Content) > 0
		);

		private int Rate(EmployeeState worker, OrderStage stage, FurnitureState stand)
		{
			int baseRate = stage == OrderStage.Development
				? checked((int)((long)BaseWorkPerWeek * 12500 / 10000))
				: BaseWorkPerWeek;
			string workPackageId = EmployeeCatalog.WorkPackageId(stage);
			long rate = (long)baseRate *
				(75 + 25 * EmployeeCatalog.SkillOf(worker)) *
				EmployeeCatalog.RolePercent(EmployeeCatalog.RoleOf(worker), stage, _balance?.Content) *
				(100 + WorkplaceBonus(worker, stage, stand, _state.Furniture)) /
				10000;
			int traitBonus = TraitWorkRateBonusBasisPoints(worker, workPackageId, _state.Furniture);
			rate = rate * (10000 + traitBonus) / 10000;
			rate = rate * MentorCapacityRemainingBasisPoints(worker.Id) / 10000;
			rate = ApplyEmployeeRateFactors(worker, rate);
			return checked((int)rate);
		}

		private long ApplyEmployeeRateFactors(EmployeeState worker, long rate)
		{
			if (!HasWellbeingRules)
			{
				return rate;
			}

			int motivation = _balance?.MotivationFactorBasisPoints(worker.Motivation)
				?? 6000 + (int)(5000L * Math.Clamp(worker.Motivation, 0, 100) / 100);
			int fatigue = _balance?.FatigueFactorBasisPoints(worker.Fatigue)
				?? 10000 - (int)(4000L * Math.Clamp(worker.Fatigue, 0, 100) / 100);
			rate = rate * motivation / 10000;
			rate = rate * fatigue / 10000;
			if (IsCrunchActive)
			{
				rate = rate * (10000 + CrunchRateBasisPoints) / 10000;
			}

			return rate;
		}

		private int TraitWorkRateBonusBasisPoints(EmployeeState worker, string workPackageId, List<FurnitureState> layout)
		{
			TraitContentDefinition trait = EmployeeCatalog.TraitOf(worker, _balance?.Content);
			if (trait == null || trait.AmountBasisPoints <= 0)
			{
				return 0;
			}

			int workPackageBonus = EmployeeCatalog.TraitWorkRateBonusBasisPoints(worker, workPackageId, _balance?.Content);
			return trait.EffectType switch
			{
				TraitEffectType.QuietZoneSpeed when IsInEffectZone(worker, layout, FurnitureEffectKind.QuietZone, "human") =>
					trait.AmountBasisPoints,
				TraitEffectType.MeetingSynergy when workPackageId == "design" &&
					IsInEffectZone(worker, layout, FurnitureEffectKind.Synergy, "design") => trait.AmountBasisPoints,
				_ => workPackageBonus
			};
		}

		private bool IsInEffectZone(
			EmployeeState worker,
			List<FurnitureState> layout,
			FurnitureEffectKind kind,
			string targetId
		)
		{
			if (_balance == null || _officeGrid.IsLegacyAndroid)
			{
				return false;
			}

			FurnitureState desk = layout.Find(item => item.Id == worker.DeskId);
			if (desk == null)
			{
				return false;
			}

			foreach (FurnitureEffectContentDefinition effect in _balance.Content.FurnitureEffects)
			{
				if (effect.Kind != kind || effect.TargetId != targetId)
				{
					continue;
				}

				Dictionary<(int, int), int> nearby = Nearby(desk, layout, effect.RadiusCells);
				foreach (FurnitureState item in layout)
				{
					if (item.DefinitionId == effect.FurnitureId && IsNearby(nearby, item, out int distance) &&
						distance <= effect.RadiusCells)
					{
						return true;
					}
				}
			}

			return false;
		}

		private int MentorCapacityUsedBasisPoints(int mentorId) => checked(_state.Employees.Count(item =>
			item.MentorId == mentorId && item.TrainingEndsAt > _state.GameSeconds) * MentorCapacityCostBasisPoints);

		private int MentorCapacityRemainingBasisPoints(int mentorId) =>
			Math.Max(0, 10000 - MentorCapacityUsedBasisPoints(mentorId));

		public IReadOnlyList<(int Employee, OrderStage Stage, int Delta)> PreviewLayoutEffects(
			List<FurnitureState> layout
		)
		{
			List<(int, OrderStage, int)> effects = new();
			foreach (EmployeeState worker in _state.Employees)
			{
				for (OrderStage stage = OrderStage.Research; stage <= OrderStage.Verification; stage++)
				{
					if (EmployeeCatalog.RolePercent(EmployeeCatalog.RoleOf(worker), stage, _balance?.Content) == 0)
					{
						continue;
					}

					int delta = BestWorkplaceBonus(worker, stage, layout) -
						BestWorkplaceBonus(worker, stage, _state.Furniture);
					if (delta != 0)
					{
						effects.Add((worker.Id, stage, delta));
					}
				}
			}

			return effects;
		}

		private int BestWorkplaceBonus(EmployeeState worker, OrderStage stage, List<FurnitureState> layout)
		{
			if (stage != OrderStage.Verification)
			{
				return WorkplaceBonus(worker, stage, null, layout);
			}

			return layout.Where(item => item.Kind == FurnitureKind.QaStand && QaSlotCount(item) > 0)
				.Select(item => WorkplaceBonus(worker, stage, item, layout)).DefaultIfEmpty(0).Max();
		}

		private int WorkplaceBonus(
			EmployeeState worker,
			OrderStage stage,
			FurnitureState stand,
			List<FurnitureState> layout
		)
		{
			if (_balance != null && !_officeGrid.IsLegacyAndroid)
			{
				if (stage != OrderStage.Verification || stand == null || QaSlotCount(stand) == 0)
				{
					return 0;
				}

				int bonusBasisPoints = 0;
				foreach (FurnitureEffectContentDefinition effect in _balance.Content.FurnitureEffects)
				{
					if (effect.FurnitureId == stand.DefinitionId && effect.Kind == FurnitureEffectKind.AdjacencySpeed &&
						effect.TargetId == "qa_near_dev" && HasNearbyDeveloper(stand, effect.RadiusCells, layout))
					{
						bonusBasisPoints = Math.Max(bonusBasisPoints, effect.AmountBasisPoints);
					}
				}

				return Math.Min(2500, Math.Max(0, bonusBasisPoints)) / 100;
			}

			return LegacyWorkplaceBonus(worker, stage, stand, layout);
		}

		private int LegacyWorkplaceBonus(
			EmployeeState worker,
			OrderStage stage,
			FurnitureState stand,
			List<FurnitureState> layout
		)
		{
			EmployeeDefinition definition = EmployeeCatalog.Get(worker.DefinitionId);
			FurnitureState desk = layout.Find(item => item.Id == worker.DeskId);
			Dictionary<(int, int), int> nearby = Nearby(desk, layout, 3);
			int bonus = layout.Any(item =>
				(item.Kind is FurnitureKind.Kitchen or FurnitureKind.CoffeeCart) && IsNearby(nearby, item, out _)
			)
				? 5
				: 0;
			if (stage == OrderStage.Research &&
				layout.Any(item =>
					item.Kind == FurnitureKind.MeetingTable && IsNearby(nearby, item, out _)
				))
			{
				bonus += 15;
			}

			if (stand != null &&
				_state.Employees.Any(item => EmployeeCatalog.RoleOf(item) == EmployeeRole.Programmer &&
					IsNearby(Nearby(layout.Find(value => value.Id == item.DeskId), layout, 2), stand, out _)
				))
			{
				bonus += 10;
			}

			if (definition.Trait == EmployeeTrait.Focus &&
				layout.Any(item =>
					item.Kind == FurnitureKind.Partition && Math.Abs(item.X - desk.X) + Math.Abs(item.Z - desk.Z) == 1
				))
			{
				bonus += 10;
			}

			if (layout.Any(item => IsNearby(nearby, item, out int distance) && distance <= 2 &&
				((stage == OrderStage.Research && item.Kind == FurnitureKind.PlanningBoard)
				|| (stage == OrderStage.Development && item.Kind == FurnitureKind.AutomationRack)
				|| (stage == OrderStage.Verification && item.Kind == FurnitureKind.Archive)
				|| (definition.Trait == EmployeeTrait.Focus && item.Kind == FurnitureKind.QuietBooth))))
			{
				bonus += 8;
			}

			return Math.Min(25, bonus);
		}

		private bool HasNearbyDeveloper(FurnitureState stand, int radius, List<FurnitureState> layout)
		{
			foreach (EmployeeState worker in _state.Employees)
			{
				if (EmployeeCatalog.RoleOf(worker) != EmployeeRole.Programmer)
				{
					continue;
				}

				FurnitureState desk = layout.Find(item => item.Id == worker.DeskId);
				if (desk == null)
				{
					continue;
				}

				Dictionary<(int, int), int> nearby = Nearby(desk, layout, radius);
				if (IsNearby(nearby, stand, out int distance) && distance <= radius)
				{
					return true;
				}
			}

			return false;
		}

		private int QaSlotCount(FurnitureState item)
		{
			if (item == null || item.Kind != FurnitureKind.QaStand)
			{
				return 0;
			}

			if (_balance == null || _officeGrid.IsLegacyAndroid)
			{
				return 1;
			}

			return _balance.TryGetFurniture(item.Kind, out FurnitureContentDefinition definition)
				? definition.QaSlots
				: 0;
		}

		private int QaCapacity(IReadOnlyList<FurnitureState> layout)
		{
			int capacity = 0;
			foreach (FurnitureState item in layout)
				capacity = checked(capacity + QaSlotCount(item));

			return capacity;
		}

		private List<FurnitureState> QaSlotFurniture(IReadOnlyList<FurnitureState> layout)
		{
			List<FurnitureState> slots = new();
			foreach (FurnitureState item in layout)
			{
				for (int slot = 0; slot < QaSlotCount(item); slot++)
					slots.Add(item);
			}

			return slots;
		}

		private Dictionary<(int, int), int> Nearby(FurnitureState origin, IReadOnlyList<FurnitureState> layout, int distance)
		{
			if (_officeGrid.IsLegacyAndroid)
			{
				return OfficeGrid.Nearby(origin, layout, distance, _state.Expanded);
			}

			return _balance == null
				? OfficeGrid.Nearby(origin, layout, distance, _officeGrid)
				: OfficeGrid.Nearby(origin, layout, distance, _officeGrid, _balance.Content);
		}

		private bool IsNearby(Dictionary<(int, int), int> nearby, FurnitureState item, out int distance)
		{
			if (_balance != null && !_officeGrid.IsLegacyAndroid &&
				!string.IsNullOrWhiteSpace(item.DefinitionId) &&
				_balance.Content.TryGetFurniture(item.DefinitionId, out FurnitureContentDefinition definition))
			{
				GridCell? approach = OfficeGrid.ApproachCell(item, definition);
				if (approach.HasValue)
				{
					return nearby.TryGetValue((approach.Value.X, approach.Value.Z), out distance);
				}

				return TryGetNearestAccessibleNeighborDistance(item, definition, nearby, out distance);
			}

			return nearby.TryGetValue(OfficeGrid.Approach(item), out distance);
		}

		private static bool TryGetNearestAccessibleNeighborDistance(
			FurnitureState item,
			FurnitureContentDefinition definition,
			Dictionary<(int, int), int> nearby,
			out int distance
		)
		{
			(int width, int depth) = OfficeGrid.Size(definition, item.Rotation);
			int nearestDistance = int.MaxValue;
			for (int x = item.X; x < item.X + width; x++)
			{
				if (nearby.TryGetValue((x, item.Z - 1), out int southDistance))
				{
					nearestDistance = Math.Min(nearestDistance, southDistance);
				}
				if (nearby.TryGetValue((x, item.Z + depth), out int northDistance))
				{
					nearestDistance = Math.Min(nearestDistance, northDistance);
				}
			}

			for (int z = item.Z; z < item.Z + depth; z++)
			{
				if (nearby.TryGetValue((item.X - 1, z), out int westDistance))
				{
					nearestDistance = Math.Min(nearestDistance, westDistance);
				}
				if (nearby.TryGetValue((item.X + width, z), out int eastDistance))
				{
					nearestDistance = Math.Min(nearestDistance, eastDistance);
				}
			}

			if (nearestDistance == int.MaxValue)
			{
				distance = 0;
				return false;
			}

			distance = nearestDistance;
			return true;
		}
	}
}