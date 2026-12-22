using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed class CompanyQuerySnapshot
	{
		private readonly IReadOnlyList<CompanyOrderSnapshot> _orders;
		private readonly IReadOnlyList<CompanyFurnitureSnapshot> _furniture;
		private readonly IReadOnlyList<CompanyFurnitureSnapshot> _storedFurniture;
		private readonly IReadOnlyList<CompanyEmployeeSnapshot> _employees;
		private readonly IReadOnlyList<CompanyCandidateSnapshot> _candidates;
		private readonly IReadOnlyList<CompanyModuleSnapshot> _modules;
		private readonly IReadOnlyList<CompanyOperationSnapshot> _operations;
		private readonly IReadOnlyList<CompanyProjectSnapshot> _projects;
		private readonly IReadOnlyList<CompanyEventSnapshot> _notices;
		private readonly IReadOnlyList<CompanyLedgerSnapshot> _ledger;
		private readonly IReadOnlyList<CompanyCatalogItemSnapshot> _catalog;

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
			CanUndoFurniture = state.FurnitureUndo != null;
			Expanded = state.Expanded;
			OfficeId = simulation.OfficeId;
			OfficeWidth = simulation.OfficeWidth;
			OfficeDepth = simulation.OfficeDepth;
			OfficeColumns = simulation.OfficeColumns;
			OfficeEntrance = simulation.OfficeEntrance;
			ShowsLegacyAnnex = simulation.ShowsLegacyAnnex;
			OfficeCapacity = simulation.OfficeCapacity;
			Chapter = state.Chapter;
			SelectedDistrict = state.SelectedDistrict;
			PositivePeriods = state.PositivePeriods;
			LastOperatingProfit = state.LastOperatingProfit;
			CompletedMigrations = state.CompletedMigrations;
			RestructuringEndsAt = state.RestructuringEndsAt;
			RescueCooldownEndsAt = state.RescueCooldownEndsAt;
			CrunchEndsAt = state.CrunchEndsAt;
			HasWellbeingRules = simulation.HasWellbeingRules;
			CrunchWeeksRemaining = simulation.CrunchWeeksRemaining;
			CrunchRateBasisPoints = simulation.CrunchRateBasisPoints;
			MotivationCrunchLoss = simulation.MotivationCrunchLoss;
			CrunchFatigueGain = simulation.CrunchFatigueGain;
			FatigueRestRecovery = simulation.FatigueRestRecovery;
			CanStartTeamCrunch = simulation.CanStartTeamCrunch;
			RescuesThisCrisis = state.RescuesThisCrisis;
			IsBankrupt = state.IsBankrupt;
			CanDeclineRescue = simulation.CanDeclineRescue;
			Notice = state.Notice == null ? null : new CompanyEventSnapshot(state.Notice);
			_orders = Array.AsReadOnly(state.Orders.Select(order => new CompanyOrderSnapshot(order, simulation, state.SelectedDistrict)).ToArray());
			_furniture = Array.AsReadOnly(state.Furniture.Select(item => new CompanyFurnitureSnapshot(item, simulation)).ToArray());
			_storedFurniture = Array.AsReadOnly(state.StoredFurniture.Select(item => new CompanyFurnitureSnapshot(item, simulation)).ToArray());
			_employees = Array.AsReadOnly(state.Employees.Select(worker => new CompanyEmployeeSnapshot(worker,
				simulation.CanSupport(EmployeeCatalog.RoleOf(worker)), EmployeeCatalog.TraitOf(worker, simulation.Content),
				simulation.MentorCapacityCostBasisPoints)).ToArray());
			_candidates = Array.AsReadOnly(state.Candidates.Select(candidate => new CompanyCandidateSnapshot(candidate,
				EmployeeCatalog.TraitOf(candidate, simulation.Content), simulation.MentorCapacityCostBasisPoints)).ToArray());
			_modules = Array.AsReadOnly(state.Modules.Select(module =>
				new CompanyModuleSnapshot(module, simulation.LatestModule(module.Capability)?.Version ?? 0)
			).ToArray());
			_operations = Array.AsReadOnly(state.Operations.Select(operation => new CompanyOperationSnapshot(operation)).ToArray());
			_projects = Array.AsReadOnly(state.Projects.Select(project => new CompanyProjectSnapshot(project)).ToArray());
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
			_catalog = Array.AsReadOnly(Enum.GetValues(typeof(FurnitureKind)).Cast<FurnitureKind>()
				.Where(kind => simulation.UsesFurnitureDefinitions
					? simulation.FurnitureDefinition(kind) != null
					: OfficeGrid.IsLegacyKind(kind))
				.Select(kind => new CompanyCatalogItemSnapshot(kind, simulation))
				.ToArray());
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
		public bool CanUndoFurniture { get; }
		public bool Expanded { get; }
		public string OfficeId { get; }
		public int OfficeWidth { get; }
		public int OfficeDepth { get; }
		public int OfficeColumns { get; }
		public GridCell OfficeEntrance { get; }
		public bool ShowsLegacyAnnex { get; }
		public int OfficeCapacity { get; }
		public CampaignChapter Chapter { get; }
		public District SelectedDistrict { get; }
		public int PositivePeriods { get; }
		public int LastOperatingProfit { get; }
		public int CompletedMigrations { get; }
		public long RestructuringEndsAt { get; }
		public long RescueCooldownEndsAt { get; }
		public long CrunchEndsAt { get; }
		public bool HasWellbeingRules { get; }
		public int CrunchWeeksRemaining { get; }
		public int CrunchRateBasisPoints { get; }
		public int MotivationCrunchLoss { get; }
		public int CrunchFatigueGain { get; }
		public int FatigueRestRecovery { get; }
		public bool CanStartTeamCrunch { get; }
		public int RescuesThisCrisis { get; }
		public bool IsBankrupt { get; }
		public bool CanDeclineRescue { get; }
		public CompanyEventSnapshot Notice { get; }
		public IReadOnlyList<CompanyOrderSnapshot> Orders => _orders;
		public IReadOnlyList<CompanyFurnitureSnapshot> Furniture => _furniture;
		public IReadOnlyList<CompanyFurnitureSnapshot> StoredFurniture => _storedFurniture;
		public IReadOnlyList<CompanyCatalogItemSnapshot> Catalog => _catalog;
		public IReadOnlyList<CompanyEmployeeSnapshot> Employees => _employees;
		public IReadOnlyList<CompanyCandidateSnapshot> Candidates => _candidates;
		public IReadOnlyList<CompanyModuleSnapshot> Modules => _modules;
		public IReadOnlyList<CompanyOperationSnapshot> Operations => _operations;
		public IReadOnlyList<CompanyProjectSnapshot> Projects => _projects;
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

		public int FurniturePrice(FurnitureKind kind) =>
			CatalogItem(kind)?.Price ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "The office does not offer this furniture.");

		public int FurnitureSaleValue(int paidPrice) =>
			checked((int)((long)paidPrice * FurnitureResaleBasisPoints / 10000));

		public bool DeliveredIn(District district) => _orders.Any(order =>
			order.Stage == OrderStage.Released && order.TemplateId != OrderCatalog.RescueId &&
			OrderCatalog.DistrictOf(order.TemplateId) == district
		);

		public bool DistrictUnlocked(District district) => CompanySimulation.DistrictUnlocked(district, Chapter);

		public bool FurnitureUnlocked(FurnitureKind kind) => CatalogItem(kind)?.Unlocked ?? false;

		public CompanyCatalogItemSnapshot CatalogItem(FurnitureKind kind) => _catalog.FirstOrDefault(item => item.Kind == kind);

		// Cells and approach of a ghost at the given position, using the same footprint rules as the placement command.
		public CompanyFootprintSnapshot Footprint(FurnitureKind kind, int x, int z, int rotation)
		{
			FurnitureState item = new() { Kind = kind, X = x, Z = z, Rotation = rotation };
			FurnitureContentDefinition definition = CatalogItem(kind)?.Definition;
			(int width, int depth, GridCell? approach) = OfficeGrid.Footprint(item, definition);
			return new CompanyFootprintSnapshot(x, z, width, depth, approach, definition?.PrefabId);
		}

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
		public readonly string DefinitionId;
		public readonly int X;
		public readonly int Z;
		public readonly int Rotation;
		public readonly int PaidPrice;
		public readonly int Width;
		public readonly int Depth;
		public readonly GridCell? Approach;
		public readonly string PrefabId;

		internal CompanyFurnitureSnapshot(FurnitureState item, CompanySimulation simulation)
		{
			PrefabId = simulation.FurnitureDefinition(item.Kind)?.PrefabId;
			Id = item.Id;
			Kind = item.Kind;
			DefinitionId = item.DefinitionId;
			X = item.X;
			Z = item.Z;
			Rotation = item.Rotation;
			PaidPrice = item.PaidPrice;
			(Width, Depth, Approach) = simulation.FurnitureFootprint(item);
		}

		public bool Covers(int x, int z) => Id != 0 && x >= X && z >= Z && x - X < Width && z - Z < Depth;
	}

	public readonly struct CompanyFootprintSnapshot
	{
		public readonly int X;
		public readonly int Z;
		public readonly int Width;
		public readonly int Depth;
		public readonly GridCell? Approach;
		public readonly string PrefabId;

		internal CompanyFootprintSnapshot(int x, int z, int width, int depth, GridCell? approach, string prefabId = null)
		{
			PrefabId = prefabId;
			X = x;
			Z = z;
			Width = width;
			Depth = depth;
			Approach = approach;
		}

		public bool Covers(int x, int z) => x >= X && z >= Z && x - X < Width && z - Z < Depth;
	}

	public readonly struct CompanyCatalogEffectSnapshot
	{
		public readonly FurnitureEffectKind Kind;
		public readonly string TargetId;
		public readonly int RadiusCells;
		public readonly int AmountBasisPoints;

		internal CompanyCatalogEffectSnapshot(FurnitureEffectContentDefinition effect)
		{
			Kind = effect.Kind;
			TargetId = effect.TargetId;
			RadiusCells = effect.RadiusCells;
			AmountBasisPoints = effect.AmountBasisPoints;
		}
	}

	// One buildable furniture kind as the build catalog shows it. Values come from the furniture definition when the office
	// uses GameData; the legacy path has no definition and exposes only price, footprint and district lock.
	public sealed class CompanyCatalogItemSnapshot
	{
		internal CompanyCatalogItemSnapshot(FurnitureKind kind, CompanySimulation simulation)
		{
			Kind = kind;
			Definition = simulation.FurnitureDefinition(kind);
			Price = simulation.FurniturePrice(kind);
			Unlocked = simulation.FurnitureAvailable(kind);
			(Width, Depth, GridCell? approach) = OfficeGrid.Footprint(new FurnitureState { Kind = kind }, Definition);
			HasApproach = approach.HasValue;
			Effects = Array.AsReadOnly(simulation.FurnitureEffects(kind).Select(effect => new CompanyCatalogEffectSnapshot(effect)).ToArray());
			if (!Unlocked)
			{
				if (Definition == null)
				{
					LockDistrict = OfficeGrid.FurnitureDistrict(kind);
				}
				else
				{
					UnlockEraId = Definition.UnlockEraId;
				}
			}
		}

		public FurnitureKind Kind { get; }
		internal FurnitureContentDefinition Definition { get; }
		public string DefinitionId => Definition?.Id;
		public string PrefabId => Definition?.PrefabId;
		public FurnitureCategory? Category => Definition?.Category;
		public int Price { get; }
		public int Width { get; }
		public int Depth { get; }
		public bool HasApproach { get; }
		public int DeskSlots => Definition?.DeskSlots ?? 0;
		public int QaSlots => Definition?.QaSlots ?? 0;
		public int TrainingSlots => Definition?.TrainingSlots ?? 0;
		public int SupportSlots => Definition?.SupportSlots ?? 0;
		public int ComputeCapacity => Definition?.ComputeCapacity ?? 0;
		public int ChargeSlots => Definition?.ChargeSlots ?? 0;
		public int PowerDraw => Definition?.PowerDraw ?? 0;
		public int EquipmentRateBasisPoints => Definition?.EquipmentRateBasisPoints ?? 10000;
		public bool Unlocked { get; }
		public District? LockDistrict { get; }
		public string UnlockEraId { get; }
		public IReadOnlyList<CompanyCatalogEffectSnapshot> Effects { get; }
	}

	public readonly struct CompanyProjectSnapshot
	{
		public readonly int Id;
		public readonly string Title;
		public readonly ProjectStage Stage;
		public readonly string GenreId;
		public readonly string TopicId;

		internal CompanyProjectSnapshot(ProjectState project)
		{
			Id = project.Id;
			Title = project.Title;
			Stage = project.Stage;
			GenreId = project.Recipe?.GenreId;
			TopicId = project.Recipe?.TopicId;
		}
	}

	public readonly struct CompanyEmployeeSnapshot
	{
		public readonly int Id;
		public readonly int DefinitionId;
		public readonly string Name;
		public readonly string AvatarId;
		public readonly EmployeeRole Role;
		public readonly int DeskId;
		public readonly int OrderId;
		public readonly int Skill;
		public readonly int Salary;
		public readonly long TrainingEndsAt;
		public readonly int MentorId;
		public readonly int Motivation;
		public readonly int Fatigue;
		public readonly bool Resting;
		public readonly bool SupportDuty;
		public readonly bool CanSupport;
		public readonly int TrainingPrice;
		public readonly CompanyTraitSnapshot Trait;

		internal CompanyEmployeeSnapshot(EmployeeState worker, bool canSupport, TraitContentDefinition trait,
			int mentorCapacityCostBasisPoints)
		{
			Id = worker.Id;
			DefinitionId = worker.DefinitionId;
			Name = worker.Name;
			AvatarId = worker.AvatarId;
			Role = EmployeeCatalog.RoleOf(worker);
			DeskId = worker.DeskId;
			OrderId = worker.OrderId;
			Skill = EmployeeCatalog.SkillOf(worker);
			Salary = worker.Salary;
			TrainingEndsAt = worker.TrainingEndsAt;
			MentorId = worker.MentorId;
			Motivation = worker.Motivation;
			Fatigue = worker.Fatigue;
			Resting = worker.Resting;
			SupportDuty = worker.SupportDuty;
			CanSupport = canSupport;
			TrainingPrice = EmployeeCatalog.TrainingPrice(worker);
			Trait = new CompanyTraitSnapshot(EmployeeCatalog.TraitIdOf(worker), trait, mentorCapacityCostBasisPoints);
		}
	}

	public readonly struct CompanyTraitSnapshot
	{
		public readonly string Id;
		public readonly string NameKey;
		public readonly TraitEffectType EffectType;
		public readonly int AmountBasisPoints;
		public readonly int MentorCapacityCostBasisPoints;
		public readonly bool HasEffect;

		internal CompanyTraitSnapshot(string id, TraitContentDefinition definition, int mentorCapacityCostBasisPoints)
		{
			Id = id;
			NameKey = definition?.NameKey ?? "trait." + id;
			EffectType = definition == null ? default : definition.EffectType;
			AmountBasisPoints = definition?.AmountBasisPoints ?? 0;
			MentorCapacityCostBasisPoints = mentorCapacityCostBasisPoints;
			HasEffect = definition != null;
		}
	}

	public readonly struct CompanyCandidateSnapshot
	{
		public readonly int Id;
		public readonly int DefinitionId;
		public readonly string Name;
		public readonly string AvatarId;
		public readonly EmployeeRole Role;
		public readonly int Skill;
		public readonly int Salary;
		public readonly int Fee;
		public readonly CompanyTraitSnapshot Trait;

		internal CompanyCandidateSnapshot(EmployeeCandidateState candidate, TraitContentDefinition trait,
			int mentorCapacityCostBasisPoints)
		{
			Id = candidate.Id;
			DefinitionId = candidate.DefinitionId;
			Name = candidate.Name;
			AvatarId = candidate.AvatarId;
			Role = candidate.Role;
			Skill = candidate.Skill;
			Salary = candidate.Salary;
			Fee = candidate.Fee;
			Trait = new CompanyTraitSnapshot(EmployeeCatalog.TraitIdOf(candidate), trait, mentorCapacityCostBasisPoints);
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
			long revision,
			PlacementIssue issue,
			IReadOnlyList<(int X, int Z)> route,
			IReadOnlyList<CompanyLayoutEffectSnapshot> effects
		)
		{
			Revision = revision;
			Issue = issue;
			Route = Array.AsReadOnly(route.ToArray());
			Effects = Array.AsReadOnly(effects.ToArray());
		}

		public PlacementIssue Issue { get; }
		public long Revision { get; }
		public IReadOnlyList<(int X, int Z)> Route { get; }
		public IReadOnlyList<CompanyLayoutEffectSnapshot> Effects { get; }
	}
}