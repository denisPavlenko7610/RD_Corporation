using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed class CompanyQuerySnapshot
	{
		private readonly IReadOnlyList<CompanyOrderSnapshot> _orders;
		private readonly IReadOnlyList<CompanyFurnitureSnapshot> _furniture;
		private readonly IReadOnlyList<CompanyEmployeeSnapshot> _employees;
		private readonly IReadOnlyList<CompanyModuleSnapshot> _modules;
		private readonly IReadOnlyList<CompanyOperationSnapshot> _operations;
		private readonly IReadOnlyList<CompanyEventSnapshot> _notices;
		private readonly IReadOnlyList<CompanyLedgerSnapshot> _ledger;
		private readonly int[] _furniturePrices;

		private CompanyQuerySnapshot(
			long revision,
			CompanyState state,
			AdvanceReport report,
			CompanySimulation simulation
		)
		{
			Revision = revision;
			Schema = state.Schema;
			GameSeconds = state.GameSeconds;
			UtcSeconds = state.UtcSeconds;
			Cash = state.Finance.Cash;
			Debt = state.Finance.Debt;
			Receipts = state.Finance.Receipts;
			Payments = state.Finance.Payments;
			Reputation = state.Reputation;
			HasQaStand = state.HasQaStand;
			Expanded = state.Expanded;
			Chapter = state.Chapter;
			SelectedDistrict = state.SelectedDistrict;
			PositivePeriods = state.PositivePeriods;
			LastOperatingProfit = state.LastOperatingProfit;
			CompletedMigrations = state.CompletedMigrations;
			RestructuringEndsAt = state.RestructuringEndsAt;
			RescueCooldownEndsAt = state.RescueCooldownEndsAt;
			RescuesThisCrisis = state.RescuesThisCrisis;
			IsBankrupt = state.IsBankrupt;
			CanDeclineRescue = simulation.CanDeclineRescue;
			Notice = state.Notice == null ? null : new CompanyEventSnapshot(state.Notice);
			_orders = Array.AsReadOnly(state.Orders.Select(order => new CompanyOrderSnapshot(order, simulation, state.SelectedDistrict)).ToArray());
			_furniture = Array.AsReadOnly(state.Furniture.Select(item => new CompanyFurnitureSnapshot(item)).ToArray());
			_employees = Array.AsReadOnly(state.Employees.Select(worker => new CompanyEmployeeSnapshot(worker)).ToArray());
			_modules = Array.AsReadOnly(state.Modules.Select(module =>
				new CompanyModuleSnapshot(module, simulation.LatestModule(module.Capability)?.Version ?? 0)
			).ToArray());
			_operations = Array.AsReadOnly(state.Operations.Select(operation => new CompanyOperationSnapshot(operation)).ToArray());
			_notices = Array.AsReadOnly(state.Notices.Select(notice => new CompanyEventSnapshot(notice)).ToArray());
			_ledger = Array.AsReadOnly(state.Finance.Transactions.Select(entry => new CompanyLedgerSnapshot(entry)).ToArray());
			Report = new CompanyAdvanceSnapshot(report);
			ReleasedContracts = simulation.ReleasedContracts;
			ReleasedReuse = simulation.ReleasedReuse;
			ActiveClients = simulation.ActiveClients;
			PublishedCapabilities = simulation.PublishedCapabilities;
			QaStandPlacement = simulation.PreviewPlacement(FurnitureKind.QaStand, 7, 2, 0);
			MonthlyRent = simulation.MonthlyRentCost;
			ExpansionCost = simulation.ExpansionCost;
			ExpansionReputationRequired = simulation.ExpansionReputationRequired;
			FurnitureResaleBasisPoints = simulation.FurnitureResaleBasisPoints;
			_furniturePrices = Enum.GetValues(typeof(FurnitureKind)).Cast<FurnitureKind>()
				.Select(simulation.FurniturePrice)
				.ToArray();
		}

		public long Revision { get; }
		public int Schema { get; }
		public long GameSeconds { get; }
		public long UtcSeconds { get; }
		public long Cash { get; }
		public long Debt { get; }
		public long Receipts { get; }
		public long Payments { get; }
		public int Reputation { get; }
		public bool HasQaStand { get; }
		public bool Expanded { get; }
		public CampaignChapter Chapter { get; }
		public District SelectedDistrict { get; }
		public int PositivePeriods { get; }
		public int LastOperatingProfit { get; }
		public int CompletedMigrations { get; }
		public long RestructuringEndsAt { get; }
		public long RescueCooldownEndsAt { get; }
		public int RescuesThisCrisis { get; }
		public bool IsBankrupt { get; }
		public bool CanDeclineRescue { get; }
		public CompanyEventSnapshot Notice { get; }
		public IReadOnlyList<CompanyOrderSnapshot> Orders => _orders;
		public IReadOnlyList<CompanyFurnitureSnapshot> Furniture => _furniture;
		public IReadOnlyList<CompanyEmployeeSnapshot> Employees => _employees;
		public IReadOnlyList<CompanyModuleSnapshot> Modules => _modules;
		public IReadOnlyList<CompanyOperationSnapshot> Operations => _operations;
		public IReadOnlyList<CompanyEventSnapshot> Notices => _notices;
		public IReadOnlyList<CompanyLedgerSnapshot> Ledger => _ledger;
		public CompanyAdvanceSnapshot Report { get; }
		public int ReleasedContracts { get; }
		public bool ReleasedReuse { get; }
		public int ActiveClients { get; }
		public int PublishedCapabilities { get; }
		public PlacementIssue QaStandPlacement { get; }
		public long MonthlyRent { get; }
		public int ExpansionCost { get; }
		public int ExpansionReputationRequired { get; }
		public int FurnitureResaleBasisPoints { get; }

		public int FurniturePrice(FurnitureKind kind) => Enum.IsDefined(typeof(FurnitureKind), kind)
			? _furniturePrices[(int)kind]
			: throw new ArgumentOutOfRangeException(nameof(kind));

		public int FurnitureSaleValue(int paidPrice) =>
			checked((int)((long)paidPrice * FurnitureResaleBasisPoints / 10000));

		public bool DeliveredIn(District district) => _orders.Any(order =>
			order.Stage == OrderStage.Released && order.TemplateId != OrderCatalog.RescueId &&
			OrderCatalog.DistrictOf(order.TemplateId) == district
		);

		public bool DistrictUnlocked(District district) => CompanySimulation.DistrictUnlocked(district, Chapter);

		public bool FurnitureUnlocked(FurnitureKind kind) =>
			DistrictUnlocked(OfficeGrid.FurnitureDistrict(kind));

		public static CompanyQuerySnapshot Create(
			long revision,
			CompanyState state,
			AdvanceReport report,
			CompanySimulation simulation
		) => new(revision, state, report, simulation);
	}

	public readonly struct CompanyOrderSnapshot
	{
		public readonly int Id;
		public readonly int TemplateId;
		public readonly OrderStage Stage;
		public readonly int Priority;
		public readonly int RemainingWork;
		public readonly long DueAt;
		public readonly bool Late;
		public readonly bool Rush;
		public readonly int Quality;
		public readonly Capability ReusedModules;
		public readonly Capability PlatformModules;
		public readonly int RecipeDebt;
		public readonly bool QualitySpecialist;
		public readonly IReadOnlyList<CompanyModulePinSnapshot> Pins;
		public readonly int SupportBacklog;
		public readonly int DeadlineBonus;
		public readonly int Price;
		public readonly int CancellationRefund;
		public readonly bool Superseded;
		public readonly bool LegacyOffer;
		public readonly bool Active;
		public readonly bool IsClient;
		public readonly bool OfferVisible;
		public readonly RecipePreview Recipe;
		public readonly RecipePreview RushRecipe;
		public readonly int SupportDemand;
		public readonly bool SubscriptionPaused;
		public readonly IReadOnlyList<CompanyMigrationSupportSnapshot> MigrationSupport;

		internal CompanyOrderSnapshot(OrderState order, CompanySimulation simulation, District selectedDistrict)
		{
			Id = order.Id;
			TemplateId = order.TemplateId;
			Stage = order.Stage;
			Priority = order.Priority;
			RemainingWork = order.RemainingWork;
			DueAt = order.DueAt;
			Late = order.Late;
			Rush = order.Rush;
			Quality = order.Quality;
			ReusedModules = order.ReusedModules;
			PlatformModules = order.PlatformModules;
			RecipeDebt = order.RecipeDebt;
			QualitySpecialist = order.QualitySpecialist;
			Pins = Array.AsReadOnly(order.Pins.Select(pin => new CompanyModulePinSnapshot(pin)).ToArray());
			SupportBacklog = order.SupportBacklog;
			DeadlineBonus = order.DeadlineBonus;
			Price = simulation.OrderReward(order);
			CancellationRefund = simulation.ContractAdvanceAmount(order.TemplateId);
			Superseded = order.Superseded;
			LegacyOffer = order.LegacyOffer;
			Active = order.Active;
			IsClient = CompanySimulation.IsClient(order);
			OfferVisible = CompanySimulation.OfferVisible(order, selectedDistrict);
			Recipe = simulation.PreviewRecipe(order.TemplateId, rush: false, reuse: true);
			RushRecipe = simulation.PreviewRecipe(order.TemplateId, rush: true, reuse: true);
			SupportDemand = simulation.SupportDemand(order);
			SubscriptionPaused = simulation.SubscriptionPaused(order);
			MigrationSupport = Array.AsReadOnly(Enum.GetValues(typeof(Capability)).Cast<Capability>()
				.Where(capability => capability != Capability.None)
				.Select(capability => new CompanyMigrationSupportSnapshot(
					capability,
					simulation.SupportDemandAfterMigration(order, capability)
				))
				.ToArray());
		}

		public int SupportDemandAfterMigration(Capability capability) =>
			MigrationSupport.FirstOrDefault(item => item.Capability == capability).Demand;
	}

	public readonly struct CompanyMigrationSupportSnapshot
	{
		public readonly Capability Capability;
		public readonly int Demand;

		internal CompanyMigrationSupportSnapshot(Capability capability, int demand)
		{
			Capability = capability;
			Demand = demand;
		}
	}

	public readonly struct CompanyFurnitureSnapshot
	{
		public readonly int Id;
		public readonly FurnitureKind Kind;
		public readonly int X;
		public readonly int Z;
		public readonly int Rotation;
		public readonly int PaidPrice;

		internal CompanyFurnitureSnapshot(FurnitureState item)
		{
			Id = item.Id;
			Kind = item.Kind;
			X = item.X;
			Z = item.Z;
			Rotation = item.Rotation;
			PaidPrice = item.PaidPrice;
		}

		public bool Covers(int x, int z)
		{
			(int width, int depth) = OfficeGrid.Size(Kind, Rotation);
			return x >= X && z >= Z && x - X < width && z - Z < depth;
		}
	}

	public readonly struct CompanyEmployeeSnapshot
	{
		public readonly int Id;
		public readonly int DefinitionId;
		public readonly int DeskId;
		public readonly int OrderId;
		public readonly int Skill;
		public readonly long TrainingEndsAt;
		public readonly bool SupportDuty;
		public readonly int TrainingPrice;

		internal CompanyEmployeeSnapshot(EmployeeState worker)
		{
			Id = worker.Id;
			DefinitionId = worker.DefinitionId;
			DeskId = worker.DeskId;
			OrderId = worker.OrderId;
			Skill = EmployeeCatalog.SkillOf(worker);
			TrainingEndsAt = worker.TrainingEndsAt;
			SupportDuty = worker.SupportDuty;
			TrainingPrice = EmployeeCatalog.TrainingPrice(worker);
		}
	}

	public readonly struct CompanyModuleSnapshot
	{
		public readonly Capability Capability;
		public readonly int Debt;
		public readonly int Version;
		public readonly int LatestVersion;

		internal CompanyModuleSnapshot(ModuleState module, int latestVersion)
		{
			Capability = module.Capability;
			Debt = module.Debt;
			Version = module.Version;
			LatestVersion = latestVersion;
		}
	}

	public readonly struct CompanyModulePinSnapshot
	{
		public readonly Capability Capability;
		public readonly int Version;

		internal CompanyModulePinSnapshot(ModulePin pin)
		{
			Capability = pin.Capability;
			Version = pin.Version;
		}
	}

	public readonly struct CompanyOperationSnapshot
	{
		public readonly int Id;
		public readonly Capability Capability;
		public readonly int Version;
		public readonly int ClientId;
		public readonly bool InQa;
		public readonly int Remaining;
		public readonly int Reward;

		internal CompanyOperationSnapshot(OfficeOperation operation)
		{
			Id = operation.Id;
			Capability = operation.Capability;
			Version = operation.Version;
			ClientId = operation.ClientId;
			InQa = operation.InQa;
			Remaining = operation.Remaining;
			Reward = operation.Reward;
		}
	}

	public sealed class CompanyEventSnapshot
	{
		internal CompanyEventSnapshot(OfficeEvent notice)
		{
			Kind = notice.Kind;
			OrderId = notice.OrderId;
			Capability = notice.Capability;
			ExpiresAt = notice.ExpiresAt;
		}

		public OfficeEventKind Kind { get; }
		public int OrderId { get; }
		public Capability Capability { get; }
		public long ExpiresAt { get; }
	}

	public readonly struct CompanyLedgerSnapshot
	{
		public readonly long Id;
		public readonly long At;
		public readonly long Amount;
		public readonly CashReason Reason;
		public readonly int ProjectId;
		public readonly long PeriodId;

		internal CompanyLedgerSnapshot(FinanceTransaction entry)
		{
			Id = entry.Id;
			At = entry.At;
			Amount = entry.Amount;
			Reason = entry.Reason;
			ProjectId = entry.ProjectId;
			PeriodId = entry.PeriodId;
		}
	}

	public sealed class CompanyAdvanceSnapshot
	{
		internal CompanyAdvanceSnapshot(AdvanceReport report)
		{
			Seconds = report?.Seconds ?? 0;
			SkippedSeconds = report?.SkippedSeconds ?? 0;
			ClockRolledBack = report?.ClockRolledBack ?? false;
			Income = report?.Income ?? 0;
			Spending = report?.Spending ?? 0;
			Released = Array.AsReadOnly(report?.Released?.ToArray() ?? Array.Empty<int>());
			FreeWorkers = report?.FreeWorkers ?? 0;
			Blocked = Array.AsReadOnly(report?.Blocked?.ToArray() ?? Array.Empty<OrderBlock>());
			Workers = Array.AsReadOnly(report?.Workers?.ToArray() ?? Array.Empty<WorkerActivity>());
			WaitingSupport = report?.WaitingSupport ?? 0;
			RunningOperations = Array.AsReadOnly(report?.RunningOperations?.ToArray() ?? Array.Empty<int>());
		}

		public long Seconds { get; }
		public long SkippedSeconds { get; }
		public bool ClockRolledBack { get; }
		public long Income { get; }
		public long Spending { get; }
		public IReadOnlyList<int> Released { get; }
		public int FreeWorkers { get; }
		public IReadOnlyList<OrderBlock> Blocked { get; }
		public IReadOnlyList<WorkerActivity> Workers { get; }
		public int WaitingSupport { get; }
		public IReadOnlyList<int> RunningOperations { get; }
	}

	public readonly struct CompanyLayoutEffectSnapshot
	{
		public readonly int Employee;
		public readonly OrderStage Stage;
		public readonly int Delta;

		internal CompanyLayoutEffectSnapshot((int Employee, OrderStage Stage, int Delta) effect)
		{
			Employee = effect.Employee;
			Stage = effect.Stage;
			Delta = effect.Delta;
		}
	}

	public sealed class FurniturePlacementPreview
	{
		internal FurniturePlacementPreview(
			PlacementIssue issue,
			IReadOnlyList<(int X, int Z)> route,
			IReadOnlyList<CompanyLayoutEffectSnapshot> effects
		)
		{
			Issue = issue;
			Route = Array.AsReadOnly(route.ToArray());
			Effects = Array.AsReadOnly(effects.ToArray());
		}

		public PlacementIssue Issue { get; }
		public IReadOnlyList<(int X, int Z)> Route { get; }
		public IReadOnlyList<CompanyLayoutEffectSnapshot> Effects { get; }
	}
}