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

		public static void Upgrade(CompanyState state, RescueRules rescueRules, CompanyBalance balance)
		{
			if (state == null)
				throw new ArgumentNullException(nameof(state));
			if (rescueRules == null)
				throw new ArgumentNullException(nameof(rescueRules));
			if (state.Schema >= Schema)
				return;

			if (state.Schema == FinanceSchema)
			{
				FinanceSystem.RebucketPeriods(state.Finance, balance?.SettlementPeriodSeconds ?? PeriodSeconds);
				new CompanySimulation(state, rescueRules, balance).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			if (state.Schema == Schema - 1)
			{
				new CompanySimulation(state, rescueRules, balance).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			FinanceSystem.UpgradeLegacy(state.Finance, balance?.SettlementPeriodSeconds ?? PeriodSeconds);
			if (state.Schema is 4 or 5)
			{
				state.RandomCursors ??= new List<RandomStreamCursor>();
				UpgradeEmployeeIds(state);
				new CompanySimulation(state, rescueRules, balance).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			if (state.Schema is not (1 or 2 or 3))
			{
				new CompanySimulation(state, rescueRules, balance).UpgradeRescueState();
				state.Schema = Schema;
				return;
			}

			CompanySimulation simulation = new(state, rescueRules, balance);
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
			simulation.UpgradeCampaign();
			simulation.UpgradeRescueState();

			state.Schema = Schema;
		}

		private void UpgradeRescueState()
		{
			if (!_rescueRules.Enabled)
				return;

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
				return;

			_state.RestructuringEndsAt = checked(_state.GameSeconds + _rescueRules.RestructuringSeconds);
			if (rescueReceipts.Length > 0 && rescueReceipts.Max() <= _state.GameSeconds &&
				_state.GameSeconds - rescueReceipts.Max() < _rescueRules.RestructuringSeconds)
				_state.RescuesThisCrisis = _rescueRules.MaximumPerCrisis;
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
			_state.Furniture = new List<FurnitureState>
			{
				new() { Id = 1, Kind = FurnitureKind.Desk, X = 1, Z = 4 },
				new() { Id = 2, Kind = FurnitureKind.Desk, X = 3, Z = 4 }
			};
			_state.Employees = new List<EmployeeState>
			{
				new() { Id = 1, DefinitionId = 1, DeskId = 1 },
				new() { Id = 2, DefinitionId = 2, DeskId = 2 }
			};
			_state.Modules = new List<ModuleState>();
			if (hasQa)
				_state.Furniture.Add(
					new FurnitureState
					{
						Id = _state.NextFurnitureId++, Kind = FurnitureKind.QaStand, X = 7, Z = 2,
						PaidPrice = QaStandCost
					}
				);
		}

		public PlacementIssue PreviewPlacement(FurnitureKind kind, int x, int z, int rotation, int moveId = 0)
		{
			if (!Enum.IsDefined(typeof(FurnitureKind), kind))
				return PlacementIssue.Outside;

			if (moveId == 0 && !DistrictUnlocked(OfficeGrid.FurnitureDistrict(kind), _state.Chapter))
				return PlacementIssue.Locked;

			if (moveId != 0 && !_state.Furniture.Any(item => item.Id == moveId && item.Kind == kind))
				return PlacementIssue.MissingItem;

			List<FurnitureState> plan = _state.Furniture.Where(item => item.Id != moveId).ToList();
			plan.Add(new FurnitureState { Id = moveId, Kind = kind, X = x, Z = z, Rotation = rotation });
			PlacementIssue issue = OfficeGrid.Validate(plan, _state.Expanded);
			return issue == PlacementIssue.Valid && moveId == 0 && !FinanceSystem.CanSpend(_state.Finance, FurniturePrice(kind))
				? PlacementIssue.Unaffordable
				: issue;
		}

		public bool Build(FurnitureKind kind, int x, int z, int rotation)
		{
			if (PreviewPlacement(kind, x, z, rotation) != PlacementIssue.Valid)
				return false;

			int price = FurniturePrice(kind);
			Spend(price, CashReason.Equipment);
			_state.Furniture.Add(
				new FurnitureState
				{
					Id = _state.NextFurnitureId++, Kind = kind, X = x, Z = z, Rotation = rotation, PaidPrice = price
				}
			);
			_state.HasQaStand |= kind == FurnitureKind.QaStand;
			RefreshRescueOffer();
			return true;
		}

		public bool MoveFurniture(int id, int x, int z, int rotation)
		{
			FurnitureState item = _state.Furniture.Find(value => value.Id == id);
			if (item == null || PreviewPlacement(item.Kind, x, z, rotation, id) != PlacementIssue.Valid)
				return false;

			item.X = x;
			item.Z = z;
			item.Rotation = rotation;
			return true;
		}

		public bool SellFurniture(int id)
		{
			FurnitureState item = _state.Furniture.Find(value => value.Id == id);
			if (item == null || _state.Employees.Any(worker => worker.DeskId == id))
				return false;

			_state.Furniture.Remove(item);
			_state.HasQaStand = _state.Furniture.Any(value => value.Kind == FurnitureKind.QaStand);
			Receive(FurnitureSaleValue(item.PaidPrice), CashReason.FurnitureSale, 0);
			RefreshRescueOffer();
			return true;
		}

		public bool Hire(int employeeId)
		{
			if (!EmployeeCatalog.IsKnown(employeeId) || _state.Employees.Any(worker => worker.DefinitionId == employeeId))
				return false;

			EmployeeDefinition candidate = EmployeeCatalog.Get(employeeId);
			FurnitureState desk = _state.Furniture.Find(item =>
				item.Kind == FurnitureKind.Desk && !_state.Employees.Any(worker => worker.DeskId == item.Id)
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
				return false;

			Spend(candidate.Fee, CashReason.Hire);
			_state.Employees.Add(new EmployeeState
			{
				Id = _state.NextEmployeeId, DefinitionId = employeeId, DeskId = desk.Id,
				SupportDuty = candidate.Role == EmployeeRole.SupportSpecialist
			});
			_state.NextEmployeeId = nextEmployeeId;
			return true;
		}

		public bool Dismiss(int employeeId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			return worker != null && _state.Employees.Remove(worker);
		}

		public bool Assign(int employeeId, int orderId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			OrderState order = Find(orderId);
			if (worker == null || (orderId != 0 && (order == null || !order.Active || EmployeeCatalog.Get(worker.DefinitionId).Role == EmployeeRole.SupportSpecialist)))
				return false;

			worker.OrderId = orderId;
			worker.SupportDuty = false;
			return true;
		}

		public bool Train(int employeeId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null || worker.TrainingEndsAt != 0 || EmployeeCatalog.SkillOf(worker) >= 5)
				return false;

			int price = EmployeeCatalog.TrainingPrice(worker);
			if (!FinanceSystem.CanSpend(_state.Finance, price))
				return false;

			FurnitureState desk = _state.Furniture.Find(item => item.Id == worker.DeskId);
			Dictionary<(int, int), int> nearby = OfficeGrid.Nearby(desk, _state.Furniture, 2, _state.Expanded);
			bool mentor = _state.Employees.Any(item =>
				item.Id != employeeId &&
				item.TrainingEndsAt == 0 &&
				EmployeeCatalog.Get(item.DefinitionId).Trait == EmployeeTrait.Mentor &&
				nearby.ContainsKey(OfficeGrid.Approach(_state.Furniture.Find(value => value.Id == item.DeskId)))
			);
			Spend(price, CashReason.Training);
			worker.TrainingEndsAt = checked(_state.GameSeconds + TrainingDurationSeconds(mentor));
			return true;
		}

		public bool ChangeDesk(int employeeId, int deskId)
		{
			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null ||
				!_state.Furniture.Any(item => item.Id == deskId && item.Kind == FurnitureKind.Desk) ||
				_state.Employees.Any(item => item.Id != employeeId && item.DeskId == deskId))
				return false;

			worker.DeskId = deskId;
			return true;
		}

		public bool RebuildRecipe(int orderId)
		{
			OrderState order = Find(orderId);
			if (order == null || order.Stage != OrderStage.Rework || order.ReusedModules == Capability.None)
				return false;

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
					reused |= capability;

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
					order.Pins.Add(new ModulePin { Capability = capability, Version = module.Version });

				order.PlatformModules |= capability;
				if (order.Rush)
					module.Debt = Math.Min(100, module.Debt + (order.QualitySpecialist ? 10 : 15));
			}
		}

		private List<ModulePin> CapabilitiesToPins(Capability mask) => Capabilities(mask)
			.Where(item => LatestModule(item) != null).Select(item => new ModulePin { Capability = item, Version = 1 }).ToList();

		private static IEnumerable<Capability> Capabilities(Capability mask)
		{
			for (int bit = (int)Capability.Slots; bit <= (int)Capability.Sync; bit *= 2)
				if (((Capability)bit & mask) != 0)
					yield return (Capability)bit;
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
				if (worker.OrderId == orderId)
					worker.OrderId = 0;
		}

		private IEnumerable<EmployeeState> EligibleWorkers(OrderState order) => _state.Employees.Where(worker =>
			worker.TrainingEndsAt == 0 && !worker.SupportDuty &&
			(worker.OrderId == 0 || worker.OrderId == order.Id) &&
			EmployeeCatalog.RolePercent(EmployeeCatalog.Get(worker.DefinitionId).Role, order.Stage) > 0
		);

		private int Rate(EmployeeState worker, OrderStage stage, FurnitureState stand)
		{
			EmployeeDefinition definition = EmployeeCatalog.Get(worker.DefinitionId);
			int baseRate = stage == OrderStage.Development
				? checked((int)((long)BaseWorkPerWeek * 12500 / 10000))
				: BaseWorkPerWeek;
			return baseRate *
				(75 + 25 * EmployeeCatalog.SkillOf(worker)) *
				EmployeeCatalog.RolePercent(definition.Role, stage) *
				(100 + WorkplaceBonus(worker, stage, stand, _state.Furniture)) /
				10000;
		}

		public IReadOnlyList<(int Employee, OrderStage Stage, int Delta)> PreviewLayoutEffects(
			List<FurnitureState> layout
		)
		{
			List<(int, OrderStage, int)> effects = new();
			foreach (EmployeeState worker in _state.Employees)
				for (OrderStage stage = OrderStage.Research; stage <= OrderStage.Verification; stage++)
				{
					if (EmployeeCatalog.RolePercent(EmployeeCatalog.Get(worker.DefinitionId).Role, stage) == 0)
						continue;

					int delta = BestWorkplaceBonus(worker, stage, layout) -
						BestWorkplaceBonus(worker, stage, _state.Furniture);
					if (delta != 0)
						effects.Add((worker.Id, stage, delta));
				}

			return effects;
		}

		private int BestWorkplaceBonus(EmployeeState worker, OrderStage stage, List<FurnitureState> layout)
		{
			if (stage != OrderStage.Verification)
				return WorkplaceBonus(worker, stage, null, layout);

			return layout.Where(item => item.Kind == FurnitureKind.QaStand)
				.Select(item => WorkplaceBonus(worker, stage, item, layout)).DefaultIfEmpty(0).Max();
		}

		private int WorkplaceBonus(
			EmployeeState worker,
			OrderStage stage,
			FurnitureState stand,
			List<FurnitureState> layout
		)
		{
			EmployeeDefinition definition = EmployeeCatalog.Get(worker.DefinitionId);
			FurnitureState desk = layout.Find(item => item.Id == worker.DeskId);
			Dictionary<(int, int), int> nearby = OfficeGrid.Nearby(desk, layout, 3, _state.Expanded);
			int bonus = layout.Any(item =>
				(item.Kind is FurnitureKind.Kitchen or FurnitureKind.CoffeeCart) && nearby.ContainsKey(OfficeGrid.Approach(item))
			)
				? 5
				: 0;
			if (stage == OrderStage.Research &&
				layout.Any(item =>
					item.Kind == FurnitureKind.MeetingTable && nearby.ContainsKey(OfficeGrid.Approach(item))
				))
				bonus += 15;

			if (stand != null &&
				_state.Employees.Any(item => EmployeeCatalog.Get(item.DefinitionId).Role == EmployeeRole.Developer &&
					OfficeGrid.Nearby(layout.Find(value => value.Id == item.DeskId), layout, 2, _state.Expanded)
						.ContainsKey(OfficeGrid.Approach(stand))
				))
				bonus += 10;

			if (definition.Trait == EmployeeTrait.Focus &&
				layout.Any(item =>
					item.Kind == FurnitureKind.Partition && Math.Abs(item.X - desk.X) + Math.Abs(item.Z - desk.Z) == 1
				))
				bonus += 10;

			if (layout.Any(item => nearby.TryGetValue(OfficeGrid.Approach(item), out int distance) && distance <= 2 &&
				((stage == OrderStage.Research && item.Kind == FurnitureKind.PlanningBoard)
				|| (stage == OrderStage.Development && item.Kind == FurnitureKind.AutomationRack)
				|| (stage == OrderStage.Verification && item.Kind == FurnitureKind.Archive)
				|| (definition.Trait == EmployeeTrait.Focus && item.Kind == FurnitureKind.QuietBooth))))
				bonus += 8;

			return Math.Min(25, bonus);
		}
	}
}