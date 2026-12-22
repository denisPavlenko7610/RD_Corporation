using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class CompanyBalanceTests
	{
		[Test]
		public void UnityIndependentCatalogDrivesSimulationTimePricesAndExpenses()
		{
			CompanyBalance balance = new(CreateCatalog());
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);

			Assert.That(balance.SettlementPeriodSeconds, Is.EqualTo(21));
			Assert.That(balance.StartYear, Is.EqualTo(2015));
			Assert.That(balance.SpeedMultipliers, Is.EqualTo(new[] { 1, 2, 4, 8 }));
			Assert.That(balance.BaseWorkPerWeek, Is.EqualTo(12));
			Assert.That(state.Finance.OpeningCash, Is.EqualTo(10000));
			Assert.That(state.Furniture.All(item => !string.IsNullOrWhiteSpace(item.DefinitionId)), Is.True);
			Assert.That(simulation.MonthlySalary(1), Is.EqualTo(275));
			Assert.That(simulation.MonthlyRentCost, Is.EqualTo(320));
			Assert.That(simulation.FurniturePrice(FurnitureKind.QaStand), Is.EqualTo(775));
			Assert.That(simulation.FurnitureSaleValue(1000), Is.EqualTo(400));
			Assert.That(simulation.TrainingDurationSeconds(hasMentor: false), Is.EqualTo(90));
			Assert.That(simulation.TrainingDurationSeconds(hasMentor: true), Is.EqualTo(78));
			Assert.That(simulation.PreviewPlacement(FurnitureKind.QaStand, 8, 2, 0), Is.EqualTo(PlacementIssue.Outside));

			OrderState order = state.Orders.Single(item => item.Id == 1);
			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			int advance = (int)((long)definition.Price * balance.ContractAdvanceBasisPoints / 10000);
			Assert.That(simulation.Accept(order.Id), Is.True);
			CompanyQuerySnapshot snapshot = CompanyQuerySnapshot.Create(0, state, new AdvanceReport(), simulation);
			Assert.That(snapshot.Orders.Single(item => item.Id == order.Id).CancellationRefund, Is.EqualTo(advance));
			int initialWork = order.RemainingWork;
			simulation.Advance(1);
			Assert.That(order.RemainingWork, Is.EqualTo(initialWork - 960));

			Assert.That(simulation.BuyQaStand(), Is.True);
			Assert.That(state.Furniture.Single(item => item.Kind == FurnitureKind.QaStand).PaidPrice, Is.EqualTo(775));
			Assert.That(simulation.Train(2), Is.True);
			Assert.That(state.Employees.Single(item => item.Id == 2).TrainingEndsAt, Is.EqualTo(79));

			simulation.Advance(balance.SettlementPeriodSeconds - 1);

			FinanceTransaction[] transactions = state.Finance.Transactions.ToArray();
			Assert.That(transactions.Where(item => item.Reason == CashReason.Payroll).Select(item => item.Amount),
				Is.EqualTo(new[] { -550L }));
			Assert.That(transactions.Where(item => item.Reason == CashReason.Rent).Select(item => item.Amount),
				Is.EqualTo(new[] { -320L }));
			Assert.That(state.Finance.Cash, Is.EqualTo(balance.StartingCash + advance - 775 - 300 - 550 - 320));
		}

		[Test]
		public void ImportedRoleRatesAffectWorkAndGeneralistCoversDemoStagesWithoutArtist()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			EmployeeState programmer = state.Employees.Single(item => item.Id == 2);
			state.Employees.RemoveAll(item => item.Id != programmer.Id);
			programmer.Role = EmployeeRole.Programmer;
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			OrderState order = state.Orders.Single(item => item.Id == 1);
			Assert.That(simulation.Accept(order.Id), Is.True);
			order.RemainingWork = 100000;

			AdvanceReport report = simulation.Advance(1);

			Assert.That(order.RemainingWork, Is.EqualTo(100000 - balance.BaseWorkPerWeek * 100));
			Assert.That(report.Workers.Any(item => item.EmployeeId == programmer.Id && item.Stage == OrderStage.Research), Is.True);
			Assert.That(simulation.CanSupport(EmployeeRole.Programmer), Is.True);
			Assert.That(simulation.SupportWorkRate(programmer), Is.EqualTo(balance.BaseWorkPerWeek * 60));

			programmer.Role = EmployeeRole.Generalist;
			order.Stage = OrderStage.Research;
			order.RemainingWork = 100000;
			AdvanceReport generalistResearchReport = simulation.Advance(1);
			Assert.That(order.RemainingWork, Is.EqualTo(100000 - balance.BaseWorkPerWeek * 80));
			Assert.That(generalistResearchReport.Workers.Any(item => item.EmployeeId == programmer.Id &&
				item.Stage == OrderStage.Research), Is.True);

			order.Stage = OrderStage.Development;
			order.RemainingWork = 100000;
			int productionBaseRate = balance.BaseWorkPerWeek * 125 / 100;
			AdvanceReport generalistDevelopmentReport = simulation.Advance(1);

			Assert.That(order.RemainingWork, Is.EqualTo(100000 - productionBaseRate * 80));
			Assert.That(generalistDevelopmentReport.Workers.Any(item => item.EmployeeId == programmer.Id &&
				item.Stage == OrderStage.Development), Is.True);

			Assert.That(simulation.BuyQaStand(), Is.True);
			order.Stage = OrderStage.Verification;
			order.RemainingWork = 100000;
			AdvanceReport generalistVerificationReport = simulation.Advance(1);

			Assert.That(order.RemainingWork, Is.EqualTo(100000 - balance.BaseWorkPerWeek * 80));
			Assert.That(generalistVerificationReport.Workers.Any(item => item.EmployeeId == programmer.Id &&
				item.Stage == OrderStage.Verification), Is.True);
		}

		[Test]
		public void ReceiptUsesCatalogDebtRepaymentRate()
		{
			CompanyBalance balance = new(CreateCatalog());
			FinanceState finance = new();
			FinanceSystem.Initialize(finance, 0);
			FinanceSystem.Charge(finance, 100, CashReason.Rent, 0, 0, balance.SettlementPeriodSeconds);

			FinanceSystem.Receive(finance, 100, CashReason.Subscription, 1, 1, balance.SettlementPeriodSeconds,
				balance.DebtRepaymentBasisPoints);

			Assert.That(finance.Cash, Is.EqualTo(50));
			Assert.That(finance.Debt, Is.EqualTo(50));
			Assert.That(FinanceSystem.IsValid(finance), Is.True);
		}

		[Test]
		public void OfficeExpansionUsesCatalogCostAndReputationRequirement()
		{
			CompanyBalance balance = new(CreateCatalog());
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			state.Reputation = balance.ExpansionReputationRequired - 1;

			CommandResult rejected = simulation.ExecuteCommand(new ExpandOfficeCommand());

			Assert.That(rejected.Succeeded, Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(balance.StartingCash));
			state.Reputation = balance.ExpansionReputationRequired;

			CommandResult expanded = simulation.ExecuteCommand(new ExpandOfficeCommand());

			Assert.That(expanded.Succeeded, Is.True);
			Assert.That(state.Expanded, Is.True);
			Assert.That(state.Finance.Cash, Is.EqualTo(balance.StartingCash - balance.ExpansionCost));
			Assert.That(state.Finance.Transactions.Last().Amount, Is.EqualTo(-balance.ExpansionCost));
		}

		[Test]
		public void FurniturePreviewChecksEraAndOfficePowerWithoutChangingState()
		{
			CompanyBalance balance = new(CreateCatalog());
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			int furnitureCount = state.Furniture.Count;
			int nextFurnitureId = state.NextFurnitureId;
			long cash = state.Finance.Cash;

			Assert.That(simulation.PreviewPlacement(FurnitureKind.AutomationRack, 5, 0, 0), Is.EqualTo(PlacementIssue.Locked));
			state.Chapter = CampaignChapter.DistrictPlatform;
			Assert.That(simulation.PreviewPlacement(FurnitureKind.AutomationRack, 5, 2, 0), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(simulation.Build(FurnitureKind.QaStand, 5, 0, 1), Is.True);
			Assert.That(simulation.PreviewPlacement(FurnitureKind.AutomationRack, 5, 2, 0), Is.EqualTo(PlacementIssue.InsufficientPower));
			FurnitureState qaStand = state.Furniture.Single(item => item.Kind == FurnitureKind.QaStand);
			Assert.That(simulation.StoreFurniture(qaStand.Id), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(simulation.PreviewPlacement(FurnitureKind.AutomationRack, 5, 2, 0), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(state.Furniture.Count, Is.EqualTo(furnitureCount));
			Assert.That(state.NextFurnitureId, Is.EqualTo(nextFurnitureId + 1));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash - 775));
			Assert.That(state.StoredFurniture.Single().Id, Is.EqualTo(qaStand.Id));
		}

		[Test]
		public void QaFurnitureEffectsUseCatalogRadiusAndDoNotStackForOneWorker()
		{
			CompanyBalance balance = new(CreateCatalog(qaEffectAmountBasisPoints: 1500));
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			FurnitureState firstStand = new()
			{
				Id = 10, Kind = FurnitureKind.QaStand, DefinitionId = "qa_stand", X = 5, Z = 4
			};
			FurnitureState secondStand = new()
			{
				Id = 11, Kind = FurnitureKind.QaStand, DefinitionId = "qa_stand", X = 2, Z = 5
			};
			List<FurnitureState> layout = new(state.Furniture) { firstStand, secondStand };

			(int Employee, OrderStage Stage, int Delta) effect = simulation.PreviewLayoutEffects(layout)
				.Single(item => item.Employee == 1 && item.Stage == OrderStage.Verification);

			Assert.That(effect.Delta, Is.EqualTo(15));

			FurnitureState farStand = new()
			{
				Id = 12, Kind = FurnitureKind.QaStand, DefinitionId = "qa_stand", X = 6, Z = 4
			};
			layout = new List<FurnitureState>(state.Furniture) { farStand };
			Assert.That(simulation.PreviewLayoutEffects(layout).Any(item =>
				item.Employee == 1 && item.Stage == OrderStage.Verification), Is.False);

			FurnitureState partition = new()
			{
				Id = 13, Kind = FurnitureKind.Partition, DefinitionId = "partition", X = 4, Z = 3
			};
			layout = new List<FurnitureState>(state.Furniture) { firstStand, partition };
			Assert.That(simulation.PreviewLayoutEffects(layout).Any(item =>
				item.Employee == 1 && item.Stage == OrderStage.Verification), Is.False);
		}

		[Test]
		public void QaFurnitureEffectUsesNearestAccessibleNeighborWithoutApproach()
		{
			CompanyBalance balance = new(CreateCatalog(qaEffectAmountBasisPoints: 1500,
				qaApproachSide: FurnitureApproachSide.None));
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			FurnitureState stand = new()
			{
				Id = 11, Kind = FurnitureKind.QaStand, DefinitionId = "qa_stand", X = 2, Z = 5
			};
			List<FurnitureState> layout = new(state.Furniture) { stand };

			(int Employee, OrderStage Stage, int Delta) effect = simulation.PreviewLayoutEffects(layout)
				.Single(item => item.Employee == 1 && item.Stage == OrderStage.Verification);

			Assert.That(effect.Delta, Is.EqualTo(15));
		}

		[Test]
		public void ComfortFurnitureDoesNotDirectlyIncreaseWorkRate()
		{
			CompanyBalance balance = new(CreateCatalog());
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			FurnitureState kitchen = new()
			{
				Id = 10, Kind = FurnitureKind.Kitchen, DefinitionId = "kitchen", X = 4, Z = 2
			};
			List<FurnitureState> layout = new(state.Furniture) { kitchen };

			Assert.That(simulation.PreviewLayoutEffects(layout).Any(item =>
				item.Employee == 2 && item.Stage == OrderStage.Development), Is.False);
		}

		[Test]
		public void QaCapacityUsesDefinitionSlotsWhenSchedulingVerification()
		{
			CompanyBalance balance = new(CreateCatalog(qaSlots: 2));
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);

			Assert.That(simulation.Build(FurnitureKind.Desk, 5, 2, 0), Is.True);
			Assert.That(simulation.Hire(3), Is.True);
			Assert.That(simulation.Build(FurnitureKind.QaStand, 5, 4, 0), Is.True);
			Assert.That(simulation.Accept(1), Is.True);
			Assert.That(simulation.Accept(2), Is.True);

			OrderState first = state.Orders.Single(item => item.Id == 1);
			OrderState second = state.Orders.Single(item => item.Id == 2);
			first.Stage = OrderStage.Verification;
			second.Stage = OrderStage.Verification;
			first.RemainingWork = 100000;
			second.RemainingWork = 100000;

			simulation.Advance(1);

			Assert.That(first.RemainingWork, Is.LessThan(100000));
			Assert.That(second.RemainingWork, Is.LessThan(100000));
		}

		[Test]
		public void QaEffectPreviewMatchesCommittedRateAndCapsAtTwentyFivePercent()
		{
			CompanyBalance balance = new(CreateCatalog(qaEffectAmountBasisPoints: 4000));
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			FurnitureState firstStand = new()
			{
				Id = 10, Kind = FurnitureKind.QaStand, DefinitionId = "qa_stand", X = 5, Z = 4
			};
			FurnitureState secondStand = new()
			{
				Id = 11, Kind = FurnitureKind.QaStand, DefinitionId = "qa_stand", X = 2, Z = 5
			};
			List<FurnitureState> layout = new(state.Furniture) { firstStand, secondStand };

			(int Employee, OrderStage Stage, int Delta) effect = simulation.PreviewLayoutEffects(layout)
				.Single(item => item.Employee == 1 && item.Stage == OrderStage.Verification);
			Assert.That(effect.Delta, Is.EqualTo(25));
			Assert.That(simulation.Build(FurnitureKind.QaStand, firstStand.X, firstStand.Z, firstStand.Rotation), Is.True);
			Assert.That(simulation.Build(FurnitureKind.QaStand, secondStand.X, secondStand.Z, secondStand.Rotation), Is.True);
			Assert.That(simulation.Accept(1), Is.True);

			OrderState order = state.Orders.Single(item => item.Id == 1);
			order.Stage = OrderStage.Verification;
			order.RemainingWork = 100000;
			simulation.Advance(1);

			Assert.That(order.RemainingWork, Is.EqualTo(98800));
		}

		[Test]
		public void OfficeRelocationPreviewIsPureAndCommitPreservesStateAndIdentity()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			OfficeContentDefinition loft = balance.GetOffice("loft");
			state.Chapter = CampaignChapter.ProductStudio;
			state.Reputation = loft.MinimumReputation;
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			Assert.That(simulation.Accept(1), Is.True);

			OrderState order = state.Orders.Single(item => item.Id == 1);
			order.Stage = OrderStage.Development;
			order.RemainingWork = 4321;
			int[] employeeIds = state.Employees.Select(item => item.Id).ToArray();
			int[] furnitureIds = state.Furniture.Select(item => item.Id).ToArray();
			int employeeId = state.Employees[0].Id;
			int deskId = state.Employees[0].DeskId;
			long cash = state.Finance.Cash;
			int transactionCount = state.Finance.Transactions.Count;
			OfficeRelocationDraft draft = simulation.CreateOfficeRelocationDraft(loft.Id);
			Assert.That(draft.StoreFurniture(deskId), Is.True);

			OfficeRelocationPreview preview = simulation.PreviewOfficeRelocation(draft);

			Assert.That(preview.IsValid, Is.True);
			Assert.That(preview.CurrentOfficeId, Is.EqualTo("garage"));
			Assert.That(preview.TargetOfficeId, Is.EqualTo(loft.Id));
			Assert.That(preview.MoveCost, Is.EqualTo(loft.MoveCost));
			Assert.That(preview.CurrentMonthlyRent, Is.EqualTo(balance.GetOffice("garage").MonthlyCost));
			Assert.That(preview.TargetMonthlyRent, Is.EqualTo(loft.MonthlyCost));
			Assert.That(preview.EmployeeCount, Is.EqualTo(employeeIds.Length));
			Assert.That(preview.TargetCapacity, Is.EqualTo(loft.Capacity));
			Assert.That(preview.PlacedFurnitureCount, Is.EqualTo(furnitureIds.Length - 1));
			Assert.That(preview.InventoryCount, Is.EqualTo(1));
			Assert.That(preview.TargetPowerCapacity, Is.EqualTo(loft.PowerCapacity));
			Assert.That(preview.EmployeesWithoutDesk, Is.EqualTo(new[] { employeeId }));
			Assert.That(preview.ActionTarget, Is.EqualTo("team"));
			Assert.That(state.OfficeId, Is.EqualTo("garage"));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash));
			Assert.That(state.Finance.Transactions.Count, Is.EqualTo(transactionCount));
			Assert.That(state.Furniture.Select(item => item.Id), Is.EqualTo(furnitureIds));
			Assert.That(state.StoredFurniture, Is.Empty);

			CommandResult result = simulation.ExecuteCommand(new RelocateOfficeCommand(draft));

			Assert.That(result.Succeeded, Is.True);
			Assert.That(state.OfficeId, Is.EqualTo(loft.Id));
			Assert.That(simulation.OfficeWidth, Is.EqualTo(loft.Width));
			Assert.That(simulation.MonthlyRentCost, Is.EqualTo(loft.MonthlyCost));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash - loft.MoveCost));
			Assert.That(state.Finance.Transactions.Count, Is.EqualTo(transactionCount + 1));
			Assert.That(state.Finance.Transactions.Last().Reason, Is.EqualTo(CashReason.OfficeMove));
			Assert.That(state.Finance.Transactions.Last().Amount, Is.EqualTo(-loft.MoveCost));
			Assert.That(state.Employees.Select(item => item.Id), Is.EqualTo(employeeIds));
			Assert.That(state.Employees[0].DeskId, Is.EqualTo(deskId));
			Assert.That(state.Furniture.Concat(state.StoredFurniture).Select(item => item.Id).OrderBy(id => id),
				Is.EqualTo(furnitureIds.OrderBy(id => id)));
			Assert.That(state.StoredFurniture.Single().Id, Is.EqualTo(deskId));
			Assert.That(order.Stage, Is.EqualTo(OrderStage.Development));
			Assert.That(order.RemainingWork, Is.EqualTo(4321));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void OfficeRelocationRejectsLockedAndUnaffordableTargetsWithoutMutation()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			OfficeContentDefinition loft = balance.GetOffice("loft");
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			OfficeRelocationDraft draft = simulation.CreateOfficeRelocationDraft(loft.Id);
			long originalCash = state.Finance.Cash;

			OfficeRelocationPreview locked = simulation.PreviewOfficeRelocation(draft);

			Assert.That(locked.IsValid, Is.False);
			Assert.That(locked.ErrorCode, Is.EqualTo("office.locked"));
			Assert.That(locked.ActionTarget, Is.EqualTo("office"));
			Assert.That(state.Finance.Cash, Is.EqualTo(originalCash));
			Assert.That(state.OfficeId, Is.EqualTo("garage"));

			state.Chapter = CampaignChapter.ProductStudio;
			state.Reputation = loft.MinimumReputation;
			long remainingCash = loft.MoveCost - 1;
			FinanceSystem.Charge(
				state.Finance,
				state.Finance.Cash - remainingCash,
				CashReason.Expansion,
				0,
				state.GameSeconds,
				balance.SettlementPeriodSeconds
			);
			long cashBeforePreview = state.Finance.Cash;

			OfficeRelocationPreview unaffordable = simulation.PreviewOfficeRelocation(draft);

			Assert.That(unaffordable.IsValid, Is.False);
			Assert.That(unaffordable.ErrorCode, Is.EqualTo("company.insufficient_funds"));
			Assert.That(unaffordable.ActionTarget, Is.EqualTo("finance"));
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforePreview));
			Assert.That(state.OfficeId, Is.EqualTo("garage"));
		}

		[Test]
		public void OfficeRelocationRejectsFurnitureOutsideTheSmallerTargetGrid()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			OfficeContentDefinition loft = balance.GetOffice("loft");
			state.OfficeId = loft.Id;
			state.Chapter = CampaignChapter.ProductStudio;
			state.Reputation = loft.MinimumReputation;
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			Assert.That(simulation.Build(FurnitureKind.Partition, 11, 7, 0), Is.True);
			int partitionId = state.Furniture.Single(item => item.Kind == FurnitureKind.Partition).Id;
			long cash = state.Finance.Cash;
			OfficeRelocationDraft draft = simulation.CreateOfficeRelocationDraft("garage");
			Assert.That(draft.MoveFurniture(partitionId, 11, 7, 0), Is.True);

			OfficeRelocationPreview preview = simulation.PreviewOfficeRelocation(draft);

			Assert.That(preview.IsValid, Is.False);
			Assert.That(preview.ErrorCode, Is.EqualTo("office.relocation_layout_invalid"));
			Assert.That(preview.LayoutIssue, Is.EqualTo(PlacementIssue.Outside));
			Assert.That(preview.ActionTarget, Is.EqualTo("build"));
			Assert.That(state.OfficeId, Is.EqualTo(loft.Id));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash));
			Assert.That(state.Furniture.Single(item => item.Id == partitionId).X, Is.EqualTo(11));
		}

		[Test]
		public void RelocationWithoutInstalledDesksBlocksAndResumesWorkWithoutLosingProgress()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			OfficeContentDefinition loft = balance.GetOffice("loft");
			state.Chapter = CampaignChapter.ProductStudio;
			state.Reputation = loft.MinimumReputation;
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			Assert.That(simulation.Accept(1), Is.True);
			EmployeeState worker = state.Employees.First(item =>
				EmployeeCatalog.Get(item.DefinitionId).Role == EmployeeRole.Programmer);
			OrderState order = state.Orders.Single(item => item.Id == 1);
			order.Stage = OrderStage.Development;
			order.RemainingWork = 100000;
			OfficeRelocationDraft draft = simulation.CreateOfficeRelocationDraft(loft.Id);
			foreach (FurnitureState item in state.Furniture)
				Assert.That(draft.StoreFurniture(item.Id), Is.True);

			CommandResult relocated = simulation.ExecuteCommand(new RelocateOfficeCommand(draft));
			Assert.That(relocated.Succeeded, Is.True);
			AdvanceReport blocked = simulation.Advance(1);

			Assert.That(blocked.Blocked.Single(item => item.OrderId == order.Id).Reason, Is.EqualTo(BlockReason.NoDesk));
			Assert.That(order.RemainingWork, Is.EqualTo(100000));

			foreach (FurnitureState item in state.StoredFurniture.ToArray())
				Assert.That(simulation.PlaceStoredFurniture(item.Id, item.X, item.Z, item.Rotation), Is.True);

			AdvanceReport resumed = simulation.Advance(balance.SecondsPerWeek);

			Assert.That(resumed.Workers.Any(item => item.EmployeeId == worker.Id), Is.True);
			Assert.That(order.RemainingWork, Is.LessThan(100000));
		}

		private static ContentRegistry CreateCatalog(
			int qaSlots = 1,
			int qaEffectAmountBasisPoints = 1000,
			FurnitureApproachSide qaApproachSide = FurnitureApproachSide.South
		)
		{
			OfficeContentDefinition garage = new(
				"garage", "office.garage", "indie", true, 9, 6, 0, 320, 6, 0, 3, 2, 1, 0
			);
			FurnitureContentDefinition qaStand = new(
				"qa_stand", "furniture.qa_stand", "indie", true, FurnitureCategory.QualityAssurance, 775, 2, 1, 0, qaSlots, 0, 0, 1, 10000, 0, 0,
				"furniture.qa_stand", qaApproachSide, true
			);
			FurnitureContentDefinition desk = new(
				"desk", "furniture.desk", "indie", true, FurnitureCategory.Work, 300, 1, 1, 1, 0, 0, 0, 0, 10000, 0, 0,
				"furniture.desk", FurnitureApproachSide.South, true
			);
			FurnitureContentDefinition rack = new(
				"rack", "furniture.rack", "ai", false, FurnitureCategory.Infrastructure, 1500, 1, 2, 0, 0, 0, 0, 3, 10000, 0, 0,
				"furniture.rack", FurnitureApproachSide.None, true
			);
			FurnitureContentDefinition kitchen = new(
				"kitchen", "furniture.kitchen", "indie", true, FurnitureCategory.Comfort, 500, 2, 1, 0, 0, 0, 0, 0, 10000, 0, 0,
				"furniture.kitchen", FurnitureApproachSide.South, true
			);
			FurnitureContentDefinition partition = new(
				"partition", "furniture.partition", "indie", true, FurnitureCategory.Comfort, 100, 1, 1, 0, 0, 0, 0, 0, 10000, 0, 0,
				"furniture.partition", FurnitureApproachSide.None, true
			);
			BalanceContentDefinition[] values =
			{
				new("seconds_per_week", 7, "seconds", "test"),
				new("weeks_per_month", 3, "weeks", "test"),
				new("weeks_per_year", 48, "weeks", "test"),
				new("start_year", 2015, "year", "test"),
				new("start_cash", 10000, "credits", "test"),
				new("start_employee_salary", 275, "credits/month", "test"),
				new("max_speed", 8, "multiplier", "test"),
				new("base_work_per_week", 12, "WU/week", "test"),
				new("forecast_short", 4, "weeks", "test"),
				new("forecast_long", 12, "weeks", "test"),
				new("debt_repay", 5000, "bp", "test"),
				new("contract_advance", 3500, "bp", "test"),
				new("contract_late_penalty", 1000, "bp", "test"),
				new("furniture_resale", 4000, "bp", "test"),
				new("mentor_training_speed", 1500, "bp", "test"),
				new("starting_motivation", 80, "points", "test"),
				new("starting_fatigue", 0, "points", "test"),
				new("fatigue_work_gain", 5, "points/week", "test"),
				new("fatigue_rest_recovery", 20, "points/week", "test"),
				new("motivation_crunch_loss", 8, "points/week", "test"),
				new("crunch_max_weeks", 2, "weeks", "test"),
				new("crunch_rate_bonus", 2500, "bp", "test"),
				new("motivation_factor_min", 6000, "bp", "test"),
				new("motivation_factor_max", 11000, "bp", "test"),
				new("fatigue_factor_min", 6000, "bp", "test"),
				new("fatigue_factor_max", 10000, "bp", "test"),
				new("office_expansion_cost", 2500, "credits", "test"),
				new("office_expansion_reputation", 9, "points", "test"),
				new("restructure_duration", 8, "weeks", "test"),
				new("rescue_cash_threshold", 500, "credits", "test"),
				new("rescue_reward", 900, "credits", "test"),
				new("rescue_cooldown", 16, "weeks", "test"),
				new("rescue_max_per_crisis", 1, "count", "test")
			};

			return new ContentRegistry(
				new[] { garage },
				new[] { qaStand, desk, rack, kitchen, partition },
				new[]
				{
					new FurnitureEffectContentDefinition("qa_stand", FurnitureEffectKind.AdjacencySpeed, "qa_near_dev", 2,
						qaEffectAmountBasisPoints),
					new FurnitureEffectContentDefinition("kitchen", FurnitureEffectKind.Comfort, "human", 3, 500)
				},
				Array.Empty<StartingFurnitureContentDefinition>(),
				Array.Empty<StartingEmployeeContentDefinition>(),
				Array.Empty<WorkPackageContentDefinition>(),
				values
			);
		}
	}
}