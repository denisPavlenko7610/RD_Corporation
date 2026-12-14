using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class CompanyOperationsTests
	{
		[Test]
		public void TypedCommandsReturnStableRejectionAndLeaveStateUnchanged()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			long cash = state.Finance.Cash;
			int employeeCount = state.Employees.Count;
			int nextEmployeeId = state.NextEmployeeId;

			CommandResult duplicateHire = simulation.ExecuteCommand(new HireEmployeeCommand(1));
			Assert.That(duplicateHire.Succeeded, Is.False);
			Assert.That(duplicateHire.ErrorCode, Is.EqualTo("employee.already_hired"));
			Assert.That(duplicateHire.Arguments.Single(), Is.EqualTo(1));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash));
			Assert.That(state.Employees.Count, Is.EqualTo(employeeCount));
			Assert.That(state.NextEmployeeId, Is.EqualTo(nextEmployeeId));

			CommandResult invalidPlacement = simulation.ExecuteCommand(
				new BuildFurnitureCommand(FurnitureKind.Partition, 99, 99, 0)
			);
			Assert.That(invalidPlacement.Succeeded, Is.False);
			Assert.That(invalidPlacement.ErrorCode, Is.EqualTo("office.placement_invalid"));
			Assert.That(invalidPlacement.Arguments.Single(), Is.EqualTo(PlacementIssue.Outside));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash));
			Assert.That(state.Furniture.Count, Is.EqualTo(2));
		}

		[Test]
		public void TypedCommandAppliesAndReturnsSuccess()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);

			CommandResult result = simulation.ExecuteCommand(new AcceptOrderCommand(1));

			Assert.That(result.Succeeded, Is.True);
			Assert.That(result.ErrorCode, Is.Null);
			Assert.That(state.Orders.Single(order => order.Id == 1).Active, Is.True);
		}

		[Test]
		public void CandidateHireChargesTheFeeOnceAndUsesAFreeDesk()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			state.Chapter = CampaignChapter.ProductStudio;
			Assert.That(simulation.Build(FurnitureKind.Desk, 5, 4, 0), Is.True);
			EmployeeCandidateState candidate = state.Candidates[0];
			long cashBeforeHire = state.Finance.Cash;

			CommandResult hire = simulation.ExecuteCommand(new HireCandidateCommand(candidate.Id));

			Assert.That(hire.Succeeded, Is.True);
			EmployeeState employee = state.Employees.Single(item => item.Name == candidate.Name);
			Assert.That(state.Employees.Where(item => item.Id != employee.Id).All(item => item.DeskId != employee.DeskId),
				Is.True);
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforeHire - candidate.Fee));
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Hire), Is.EqualTo(1));
			Assert.That(state.Finance.Transactions.Single(item => item.Reason == CashReason.Hire).Amount,
				Is.EqualTo(-candidate.Fee));
			Assert.That(state.Candidates.Any(item => item.Id == candidate.Id), Is.False);

			CommandResult duplicateHire = simulation.ExecuteCommand(new HireCandidateCommand(candidate.Id));
			Assert.That(duplicateHire.Succeeded, Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforeHire - candidate.Fee));
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Hire), Is.EqualTo(1));

			EmployeeCandidateState nextCandidate = state.Candidates.First();
			CommandResult noFreeDesk = simulation.ExecuteCommand(new HireCandidateCommand(nextCandidate.Id));
			Assert.That(noFreeDesk.Succeeded, Is.False);
			Assert.That(noFreeDesk.ErrorCode, Is.EqualTo("office.no_free_desk"));
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforeHire - candidate.Fee));
			simulation.Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Transactions.Single(item => item.Reason == CashReason.Payroll).Amount,
				Is.EqualTo(-(state.Employees.Sum(item => simulation.MonthlySalary(item)))));
		}

		[Test]
		public void DeskAssignmentRejectsMissingAndOccupiedDesksWithoutMutation()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			EmployeeState worker = state.Employees[0];
			EmployeeState otherWorker = state.Employees[1];
			int originalDeskId = worker.DeskId;
			FurnitureState occupiedDesk = state.Furniture.Single(item => item.Id == otherWorker.DeskId);

			CommandResult missingDesk = simulation.ExecuteCommand(new ChangeEmployeeDeskCommand(worker.Id, 999));
			CommandResult occupiedDeskAssignment = simulation.ExecuteCommand(
				new ChangeEmployeeDeskCommand(worker.Id, otherWorker.DeskId));
			FurnitureKind originalKind = occupiedDesk.Kind;
			occupiedDesk.Kind = FurnitureKind.Partition;
			CommandResult nonDeskFurniture = simulation.ExecuteCommand(new ChangeEmployeeDeskCommand(worker.Id, occupiedDesk.Id));
			occupiedDesk.Kind = originalKind;

			Assert.That(missingDesk.Succeeded, Is.False);
			Assert.That(missingDesk.ErrorCode, Is.EqualTo("office.desk_not_found"));
			Assert.That(occupiedDeskAssignment.Succeeded, Is.False);
			Assert.That(occupiedDeskAssignment.ErrorCode, Is.EqualTo("office.desk_occupied"));
			Assert.That(nonDeskFurniture.Succeeded, Is.False);
			Assert.That(nonDeskFurniture.ErrorCode, Is.EqualTo("office.desk_not_found"));
			Assert.That(worker.DeskId, Is.EqualTo(originalDeskId));
			Assert.That(otherWorker.DeskId, Is.Not.EqualTo(worker.DeskId));
		}

		[Test]
		public void DismissalPaysOneMonthlySalaryAndReleasesWorkAndDesk()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			EmployeeState dismissed = state.Employees[0];
			EmployeeState retained = state.Employees[1];
			OrderState order = state.Orders.Single(item => item.Id == 1);
			Assert.That(simulation.ExecuteCommand(new AcceptOrderCommand(order.Id)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new AssignEmployeeCommand(dismissed.Id, order.Id)).Succeeded, Is.True);
			long compensation = simulation.MonthlySalary(dismissed);
			long cashBeforeDismissal = state.Finance.Cash;
			int remainingWork = order.RemainingWork;

			CommandResult dismissal = simulation.ExecuteCommand(new DismissEmployeeCommand(dismissed.Id));

			Assert.That(dismissal.Succeeded, Is.True);
			Assert.That(state.Employees.Any(item => item.Id == dismissed.Id), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforeDismissal - compensation));
			FinanceTransaction compensationEntry = state.Finance.Transactions.Single(item =>
				item.Reason == CashReason.DismissalCompensation);
			Assert.That(compensationEntry.Amount, Is.EqualTo(-compensation));
			Assert.That(order.Active, Is.True);
			Assert.That(order.RemainingWork, Is.EqualTo(remainingWork));
			Assert.That(simulation.ExecuteCommand(new AssignEmployeeCommand(retained.Id, order.Id)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new ChangeEmployeeDeskCommand(retained.Id, dismissed.DeskId)).Succeeded, Is.True);

			Assert.That(simulation.ExecuteCommand(new DismissEmployeeCommand(dismissed.Id)).Succeeded, Is.False);
			Assert.That(state.Finance.Transactions.Last().Amount, Is.EqualTo(-compensation));
			simulation.Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Transactions.Single(item => item.Reason == CashReason.Payroll).Amount,
				Is.EqualTo(-simulation.MonthlySalary(retained)));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void UnfundedDismissalCompensationUsesDebtWithoutNegativeCash()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			FinanceSystem.Initialize(state.Finance, 100);
			CompanySimulation simulation = new(state);
			EmployeeState dismissed = state.Employees[0];
			long compensation = simulation.MonthlySalary(dismissed);

			CommandResult dismissal = simulation.ExecuteCommand(new DismissEmployeeCommand(dismissed.Id));

			Assert.That(dismissal.Succeeded, Is.True);
			Assert.That(state.Finance.Cash, Is.Zero);
			Assert.That(state.Finance.Debt, Is.EqualTo(compensation - 100));
			Assert.That(state.Finance.Transactions.Single(item => item.Reason == CashReason.DismissalCompensation).Amount,
				Is.EqualTo(-100));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void AnnexRequiresMoneyAndReputationAndUsesTheDoorway()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation sim = new(state);
			Assert.That(sim.Expand(), Is.False);
			Assert.That(sim.Build(FurnitureKind.Desk, 10, 4, 0), Is.False);
			state.Reputation = 6;
			Assert.That(sim.Expand(), Is.True);
			Assert.That(sim.Expand(), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(4200));
			Assert.That(sim.Build(FurnitureKind.Desk, 10, 4, 0), Is.True);
			Assert.That(sim.Build(FurnitureKind.Partition, 8, 2, 0), Is.True);
			Assert.That(sim.PreviewPlacement(FurnitureKind.Partition, 8, 3, 0), Is.EqualTo(PlacementIssue.NoAccess));

			FurnitureState desk = state.Furniture.Last(item => item.Kind == FurnitureKind.Desk);
			Assert.That(OfficeGrid.Route(desk, state.Furniture, true), Does.Contain((9, 3)));
		}

		[Test]
		public void StabilizationPublishesAfterQaAndMigrationLeavesExistingClientsPinnedUntilComplete()
		{
			CompanyState state = ReleasedCompany();
			CompanySimulation sim = new(state);
			ModulePin pin = state.Orders[0].Pins.Single();
			Assert.That(pin.Version, Is.EqualTo(1));
			Assert.That(sim.Stabilize(Capability.Slots), Is.True);
			Assert.That(sim.Stabilize(Capability.Slots), Is.False);
			sim.Advance(194);
			Assert.That(sim.LatestModule(Capability.Slots).Version, Is.EqualTo(1));
			sim.Advance(1);
			Assert.That(sim.LatestModule(Capability.Slots).Version, Is.EqualTo(2));
			Assert.That(sim.LatestModule(Capability.Slots).Debt, Is.Zero);
			Assert.That(state.Modules.Single(item => item.Version == 1).Debt, Is.EqualTo(20));
			Assert.That(pin.Version, Is.EqualTo(1));
			Assert.That(sim.SupportDemandAfterMigration(state.Orders[0], Capability.Slots), Is.LessThan(sim.SupportDemand(state.Orders[0])));
			Assert.That(sim.MigrateClient(1, Capability.Slots), Is.True);
			Assert.That(sim.MigrateClient(1, Capability.Slots), Is.False);
			sim.Advance(74);
			Assert.That(pin.Version, Is.EqualTo(1));
			sim.Advance(1);
			Assert.That(pin.Version, Is.EqualTo(2));
		}

		[Test]
		public void SupportCanResumeSubscriptionAfterTheBacklogFreezesIt()
		{
			CompanyState state = ReleasedCompany();
			state.Finance.OpeningCash = checked(state.Finance.OpeningCash + 50000);
			state.Finance.Cash = checked(state.Finance.Cash + 50000);
			CompanySimulation sim = new(state);
			OrderState client = state.Orders[0];
			sim.Advance(2400 - state.GameSeconds);
			Assert.That(sim.SubscriptionPaused(client), Is.True);
			int pausedPayments = state.Finance.Transactions.Count(item => item.Reason == CashReason.Subscription);
			Assert.That(pausedPayments, Is.GreaterThan(0));
			Assert.That(sim.SetSupportDuty(2, true), Is.False);
			Assert.That(sim.SetSupportDuty(1, true), Is.True);
			Assert.That(sim.Build(FurnitureKind.SupportDesk, 5, 2, 0), Is.True);
			AdvanceReport supportWork = sim.Advance(1);
			Assert.That(supportWork.Workers.Any(item => item.EmployeeId == 1 && item.Stage == OrderStage.Support), Is.True);
			sim.Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Subscription), Is.EqualTo(pausedPayments));
			sim.Advance(CompanySimulation.PeriodSeconds * 17L);
			int recoverySeconds = 0;
			while (client.SupportBacklog > 0 && recoverySeconds < CompanySimulation.PeriodSeconds)
			{
				sim.Advance(1);
				recoverySeconds++;
			}

			Assert.That(client.SupportBacklog, Is.Zero);
			Assert.That(sim.SubscriptionPaused(client), Is.False);
			long backlogClearedAt = state.GameSeconds;
			sim.Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Transactions.Any(item => item.Reason == CashReason.Subscription && item.At > backlogClearedAt), Is.True);
		}

		[Test]
		public void AuthoredEventsRequireAResponseAndGrantEachRewardOnce()
		{
			CompanyState state = ReleasedCompany();
			CompanySimulation sim = new(state);
			Assert.That(state.Notice.Kind, Is.EqualTo(OfficeEventKind.FirstRelease));
			Assert.That(sim.ResolveEvent(true), Is.True);
			Assert.That(sim.ResolveEvent(true), Is.False);
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.EventReward), Is.EqualTo(1));

			Assert.That(sim.Accept(2), Is.True);
			sim.Advance(119);
			Assert.That(state.Notice, Is.Null);
			sim.Advance(1);
			Assert.That(state.Notice.Kind, Is.EqualTo(OfficeEventKind.Deadline));
			Assert.That(sim.ResolveEvent(true), Is.True);
			sim.Advance(1000);
			Assert.That(state.Finance.Transactions.Single(entry => entry.Reason == CashReason.EventReward && entry.ProjectId == 2).Amount, Is.EqualTo(180));

			Assert.That(sim.Stabilize(Capability.Slots), Is.True);
			sim.Advance(195);
			Assert.That(state.Notice.Kind, Is.EqualTo(OfficeEventKind.Pilot));
			int client = state.Notice.OrderId;
			Assert.That(sim.ResolveEvent(true), Is.True);
			sim.Advance(75);
			Assert.That(state.Finance.Transactions.Single(entry => entry.Reason == CashReason.EventReward && entry.Amount == 240).ProjectId, Is.EqualTo(client));
		}

		[Test]
		public void OperationsAndExpiringEventsAreIndependentOfClockChunking()
		{
			CompanyState online = ReleasedCompany();
			CompanySimulation sim = new(online);
			sim.Stabilize(Capability.Slots);
			Assert.That(sim.Build(FurnitureKind.SupportDesk, 5, 2, 0), Is.True);
			Assert.That(sim.Build(FurnitureKind.Desk, 6, 4, 0), Is.True);
			Assert.That(sim.Hire(3), Is.True);
			Assert.That(sim.SetSupportDuty(3, true), Is.True);
			CompanyState offline = JsonUtility.FromJson<CompanyState>(JsonUtility.ToJson(online));

			long start = online.UtcSeconds;
			for (long now = start + 11; now < start + 1600; now += 11)
				sim.AdvanceTo(now, offline: false);

			sim.AdvanceTo(start + 1600, offline: false);
			new CompanySimulation(offline).AdvanceTo(start + 1600, offline: true);
			Assert.That(JsonUtility.ToJson(offline), Is.EqualTo(JsonUtility.ToJson(online)));
			Assert.That(online.Finance.Transactions.Any(item => item.Reason == CashReason.EventReward), Is.False);
			Assert.That(online.Orders[0].SupportBacklog, Is.Zero);
		}

		private static CompanyState ReleasedCompany()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation sim = new(state);
			sim.BuyQaStand();
			sim.Accept(1, rush: true);
			sim.AdvanceTo(1310, offline: false);
			return state;
		}
	}
}
