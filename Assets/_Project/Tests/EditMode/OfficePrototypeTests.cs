using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class OfficePrototypeTests
	{
		[Test]
		public void GridRejectsOverlapsAndBlockedApproachesWithoutCharging()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);

			Assert.That(
				simulation.PreviewPlacement(FurnitureKind.Partition, 4, 0, 0),
				Is.EqualTo(PlacementIssue.Occupied)
			);
			Assert.That(
				simulation.PreviewPlacement(FurnitureKind.Partition, 1, 3, 0),
				Is.EqualTo(PlacementIssue.NoAccess)
			);
			Assert.That(
				simulation.PreviewPlacement(FurnitureKind.QaStand, 8, 0, 1),
				Is.EqualTo(PlacementIssue.Outside)
			);
			Assert.That(simulation.Build(FurnitureKind.Desk, 1, 4, 0), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(6000));

			Assert.That(simulation.Build(FurnitureKind.QaStand, 5, 0, 1), Is.True);
			FurnitureState stand = state.Furniture.Single(item => item.Kind == FurnitureKind.QaStand);
			Assert.That(OfficeGrid.Size(stand.Kind, stand.Rotation), Is.EqualTo((2, 1)));
			Assert.That(OfficeGrid.Approach(stand), Is.EqualTo(OfficeGrid.Entrance));
			Assert.That(simulation.MoveFurniture(stand.Id, 1, 4, 0), Is.False);
			Assert.That(simulation.MoveFurniture(stand.Id, 7, 2, 0), Is.True);
			Assert.That(state.Finance.Cash, Is.EqualTo(5550));
			Assert.That(simulation.SellFurniture(stand.Id), Is.True);
			Assert.That(state.Finance.Cash, Is.EqualTo(5775));
			Assert.That(state.HasQaStand, Is.False);
		}

		[Test]
		public void FurnitureSaleDoesNotRemoveItemWhenRefundCannotBeRecorded()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Build(FurnitureKind.Partition, 5, 0, 0), Is.True);
			FurnitureState partition = state.Furniture.Single(item => item.Kind == FurnitureKind.Partition);
			FinanceSystem.Initialize(state.Finance, long.MaxValue);

			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
			Assert.That(simulation.SellFurniture(partition.Id), Is.False);
			Assert.That(state.Furniture, Does.Contain(partition));
			Assert.That(state.Finance.Cash, Is.EqualTo(long.MaxValue));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void ActiveQaStandRequiresConfirmationBeforeSaleOrStorage()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Build(FurnitureKind.QaStand, 5, 0, 1), Is.True);
			FurnitureState stand = state.Furniture.Single(item => item.Kind == FurnitureKind.QaStand);
			OrderState order = state.Orders.First();
			order.Stage = OrderStage.Verification;
			order.RemainingWork = 10;

			Assert.That(simulation.StoreFurniture(stand.Id), Is.EqualTo(PlacementIssue.InUse));
			Assert.That(simulation.SellFurniture(stand.Id), Is.False);
			Assert.That(state.Furniture.Any(item => item.Id == stand.Id), Is.True);
			Assert.That(simulation.ExecuteCommand(new SellFurnitureCommand(stand.Id)).Succeeded, Is.False);
			Assert.That(simulation.StoreFurniture(stand.Id, confirmActiveResourceShutdown: true), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(state.StoredFurniture.Single().Id, Is.EqualTo(stand.Id));
			Assert.That(state.HasQaStand, Is.False);
			Assert.That(simulation.PlaceStoredFurniture(stand.Id, 5, 0, 1), Is.True);
			Assert.That(simulation.ExecuteCommand(new SellFurnitureCommand(stand.Id, confirmed: true)).Succeeded, Is.True);
			Assert.That(state.Finance.Cash, Is.EqualTo(5775));
			Assert.That(state.HasQaStand, Is.False);
		}

		[Test]
		public void FurnitureSaleCannotBeUndone()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0)).Succeeded, Is.True);
			FurnitureState partition = state.Furniture.Single(item => item.Kind == FurnitureKind.Partition);

			Assert.That(simulation.ExecuteCommand(new SellFurnitureCommand(partition.Id, confirmed: true)).Succeeded, Is.True);
			Assert.That(state.Furniture.Any(item => item.Id == partition.Id), Is.False);
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.False);
		}

		[Test]
		public void FurniturePurchaseAtZeroCashIsRejectedWithoutChangingTheOffice()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			FinanceSystem.Initialize(state.Finance, 0);
			CompanySimulation simulation = new(state);
			int furnitureCount = state.Furniture.Count;
			int nextFurnitureId = state.NextFurnitureId;

			Assert.That(simulation.PreviewPlacement(FurnitureKind.QaStand, 5, 0, 1),
				Is.EqualTo(PlacementIssue.Unaffordable));
			Assert.That(simulation.Build(FurnitureKind.QaStand, 5, 0, 1), Is.False);
			Assert.That(state.Furniture.Count, Is.EqualTo(furnitureCount));
			Assert.That(state.NextFurnitureId, Is.EqualTo(nextFurnitureId));
			Assert.That(state.Finance.Cash, Is.Zero);
			Assert.That(state.Finance.Transactions, Is.Empty);
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void BuildUndoRefundsThroughACompensatingTransactionAndExpiresAfterATick()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			long cashBefore = state.Finance.Cash;

			Assert.That(simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0)).Succeeded, Is.True);
			FurnitureState built = state.Furniture.Single(item => item.Kind == FurnitureKind.Partition);
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.True);
			Assert.That(state.Furniture.Any(item => item.Id == built.Id), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBefore));
			Assert.That(state.NextFurnitureId, Is.EqualTo(built.Id + 1));
			Assert.That(state.Finance.Transactions.Select(item => item.Reason), Does.Contain(CashReason.FurnitureUndo));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);

			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.False);
			Assert.That(simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0)).Succeeded, Is.True);
			simulation.Advance(1);
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.False);
		}

		[Test]
		public void StoreAndPlacePreserveFurnitureIdentityAndPaidPrice()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0)).Succeeded, Is.True);
			FurnitureState built = state.Furniture.Single(item => item.Kind == FurnitureKind.Partition);
			int nextId = state.NextFurnitureId;

			Assert.That(simulation.ExecuteCommand(new StoreFurnitureCommand(built.Id)).Succeeded, Is.True);
			Assert.That(state.Furniture.Any(item => item.Id == built.Id), Is.False);
			Assert.That(state.StoredFurniture.Single(), Is.EqualTo(built));
			CompanyStateDto savedState = CompanyStateDto.FromState(state);
			CompanyState restoredState = savedState.ToState();
			Assert.That(restoredState.StoredFurniture.Single().Id, Is.EqualTo(built.Id));
			Assert.That(restoredState.StoredFurniture.Single().PaidPrice, Is.EqualTo(built.PaidPrice));

			Assert.That(simulation.ExecuteCommand(new PlaceStoredFurnitureCommand(built.Id, 6, 0, 0)).Succeeded, Is.True);
			FurnitureState placed = state.Furniture.Single(item => item.Id == built.Id);
			Assert.That(placed.PaidPrice, Is.EqualTo(built.PaidPrice));
			Assert.That(placed.X, Is.EqualTo(6));
			Assert.That(state.StoredFurniture, Is.Empty);
			Assert.That(state.NextFurnitureId, Is.EqualTo(nextId));
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.True);
			Assert.That(state.StoredFurniture.Single().Id, Is.EqualTo(built.Id));
		}

		[Test]
		public void MoveUndoRestoresTheSameAssignedDeskWithoutChangingItsPrice()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			FurnitureState desk = state.Furniture.Single(item => item.Id == 1);
			int originalX = desk.X;
			int originalZ = desk.Z;
			int originalPrice = desk.PaidPrice;

			Assert.That(simulation.ExecuteCommand(new MoveFurnitureCommand(desk.Id, 5, 4, 0)).Succeeded, Is.True);
			Assert.That(desk.X, Is.EqualTo(5));
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.True);
			Assert.That(desk.X, Is.EqualTo(originalX));
			Assert.That(desk.Z, Is.EqualTo(originalZ));
			Assert.That(desk.PaidPrice, Is.EqualTo(originalPrice));
			Assert.That(state.Employees.Single(worker => worker.Id == 1).DeskId, Is.EqualTo(desk.Id));
		}

		[Test]
		public void AssignedFurnitureCannotBeStoredAndOnlyAcceptedCommandsReplaceUndo()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.ExecuteCommand(new StoreFurnitureCommand(1)).Succeeded, Is.False);
			Assert.That(state.Furniture.Any(item => item.Id == 1), Is.True);

			Assert.That(simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new SellFurnitureCommand(999)).Succeeded, Is.False);
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.True);
			Assert.That(state.Furniture.Any(item => item.Kind == FurnitureKind.Partition), Is.False);

			Assert.That(simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new MoveFurnitureCommand(1, 5, 4, 0)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new UndoFurnitureCommand()).Succeeded, Is.True);
			Assert.That(state.Furniture.Any(item => item.Kind == FurnitureKind.Partition), Is.True);
			Assert.That(state.Furniture.Single(item => item.Id == 1).X, Is.EqualTo(1));
		}

		[Test]
		public void AWallAcrossTheRoomCannotDisconnectReachableDesks()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			for (int x = 0; x < OfficeGrid.Width - 1; x++)
				Assert.That(simulation.Build(FurnitureKind.Partition, x, 1, 0), Is.True);

			Assert.That(
				simulation.PreviewPlacement(FurnitureKind.Partition, 8, 1, 0),
				Is.EqualTo(PlacementIssue.NoAccess)
			);
		}

		[Test]
		public void HireNeedsAnEmptyDeskAndChargesTheListedSalary()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Hire(3), Is.False);
			Assert.That(simulation.Build(FurnitureKind.Desk, 5, 4, 0), Is.True);
			Assert.That(simulation.Hire(3), Is.True);
			Assert.That(simulation.Hire(3), Is.False);
			EmployeeState tester = state.Employees.Single(item => item.Id == 3);
			Assert.That(simulation.ChangeDesk(3, 2), Is.False);
			Assert.That(simulation.SellFurniture(tester.DeskId), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(5520));

			simulation.Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Transactions.Single(item => item.Reason == CashReason.Payroll).Amount, Is.EqualTo(-790));
			Assert.That(simulation.Dismiss(3), Is.True);
			Assert.That(simulation.Hire(3), Is.True);
			EmployeeState rehired = state.Employees.Single(item => item.DefinitionId == 3);
			Assert.That(rehired.Id, Is.EqualTo(4));
			Assert.That(simulation.Dismiss(rehired.Id), Is.True);
			Assert.That(state.NextEmployeeId, Is.EqualTo(5));
			Assert.That(simulation.SellFurniture(tester.DeskId), Is.True);
		}

		[Test]
		public void NearbyQaChangesTheReleaseTimeThroughTheSameSimulation()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			FurnitureState stand = new() { Kind = FurnitureKind.QaStand, X = 5, Z = 4 };
			List<FurnitureState> projected = new(state.Furniture) { stand };
			Assert.That(simulation.PreviewLayoutEffects(projected), Does.Contain((1, OrderStage.Verification, 10)));
			IReadOnlyList<(int X, int Z)> route = OfficeGrid.Route(stand, projected);
			Assert.That(route[0], Is.EqualTo(OfficeGrid.Entrance));
			Assert.That(route[^1], Is.EqualTo(OfficeGrid.Approach(stand)));
			Assert.That(route.Any(cell => projected.Any(item => OfficeGrid.Covers(item, cell.X, cell.Z))), Is.False);
			Assert.That(simulation.Build(FurnitureKind.QaStand, 5, 4, 0), Is.True);
			simulation.Accept(1);
			Assert.That(simulation.Advance(327).Released, Is.Empty);
			Assert.That(simulation.Advance(1).Released, Is.EqualTo(new[] { 1 }));
		}

		[Test]
		public void ManualOrderAssignmentPreservesWorkAndNeverDoubleBooksAnEmployee()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.Accept(1);
			simulation.Advance(10);
			int remaining = state.Orders[0].RemainingWork;
			simulation.Accept(2);
			Assert.That(simulation.Assign(1, 2), Is.True);

			AdvanceReport report = simulation.Advance(10);
			Assert.That(state.Orders[0].RemainingWork, Is.EqualTo(remaining));
			Assert.That(report.Blocked.Single(item => item.OrderId == 1).Reason, Is.EqualTo(BlockReason.NoWorker));
			Assert.That(report.Workers.Count(item => item.EmployeeId == 1), Is.EqualTo(1));
			Assert.That(report.Workers.Single(item => item.EmployeeId == 1).OrderId, Is.EqualTo(2));
			Assert.That(simulation.Assign(1, 999), Is.False);
			Assert.That(simulation.Assign(1, 0), Is.True);
			simulation.Advance(10);
			Assert.That(state.Orders[0].RemainingWork, Is.LessThan(remaining));
		}

		[Test]
		public void TrainingCompletesAtAnOfflineBoundaryAndUsesAnAdjacentMentor()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Train(2), Is.True);
			Assert.That(simulation.Train(2), Is.False);
			Assert.That(state.Employees[1].TrainingEndsAt, Is.EqualTo(72));

			simulation.AdvanceTo(1071, offline: true);
			Assert.That(EmployeeCatalog.SkillOf(state.Employees[1]), Is.EqualTo(1));
			simulation.AdvanceTo(1072, offline: true);
			Assert.That(EmployeeCatalog.SkillOf(state.Employees[1]), Is.EqualTo(2));
			Assert.That(state.Employees[1].TrainingEndsAt, Is.Zero);
		}

		[Test]
		public void TrainingPausesAssignedWorkAndResumesItAfterSkillGain()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);
			state.Employees.RemoveAll(item => item.Id != worker.Id);
			CompanySimulation simulation = new(state);
			OrderState order = state.Orders.Single(item => item.Id == 1);
			Assert.That(simulation.Accept(order.Id), Is.True);
			order.RemainingWork = 100000;
			Assert.That(simulation.Assign(worker.Id, order.Id), Is.True);
			Assert.That(simulation.ExecuteCommand(new TrainEmployeeCommand(worker.Id)).Succeeded, Is.True);

			long remainingWork = order.RemainingWork;
			AdvanceReport trainingReport = simulation.Advance(1);
			Assert.That(order.RemainingWork, Is.EqualTo(remainingWork));
			Assert.That(trainingReport.Workers.Any(item => item.EmployeeId == worker.Id), Is.False);
			Assert.That(worker.OrderId, Is.EqualTo(order.Id));

			long secondsUntilCompletion = worker.TrainingEndsAt - state.GameSeconds;
			simulation.Advance(secondsUntilCompletion - 1);
			Assert.That(EmployeeCatalog.SkillOf(worker), Is.EqualTo(1));
			Assert.That(worker.TrainingEndsAt, Is.GreaterThan(state.GameSeconds));
			simulation.Advance(1);
			Assert.That(EmployeeCatalog.SkillOf(worker), Is.EqualTo(2));
			Assert.That(worker.TrainingEndsAt, Is.Zero);

			AdvanceReport resumedReport = simulation.Advance(1);
			Assert.That(resumedReport.Workers.Single(item => item.EmployeeId == worker.Id).OrderId, Is.EqualTo(order.Id));
			Assert.That(order.RemainingWork, Is.LessThan(remainingWork));
		}

		[Test]
		public void TrainingRaisesSkillToCapAndCannotTrainAgain()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			EmployeeState worker = state.Employees.Single(item => item.Id == 2);
			worker.Skill = 4;
			long cashBeforeTraining = state.Finance.Cash;
			int trainingPrice = EmployeeCatalog.TrainingPrice(worker);

			Assert.That(simulation.ExecuteCommand(new TrainEmployeeCommand(worker.Id)).Succeeded, Is.True);
			long trainingDuration = worker.TrainingEndsAt - state.GameSeconds;
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforeTraining - trainingPrice));
			simulation.Advance(trainingDuration);

			Assert.That(EmployeeCatalog.SkillOf(worker), Is.EqualTo(5));
			Assert.That(simulation.ExecuteCommand(new TrainEmployeeCommand(worker.Id)).Succeeded, Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(cashBeforeTraining - trainingPrice));
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Training), Is.EqualTo(1));
		}

		[Test]
		public void ReusingAShippedCapabilityDiscountsItsShareAndCarriesDebt()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1, rush: true);
			simulation.Advance(310);
			Assert.That(state.Modules.Single().Capability, Is.EqualTo(Capability.Slots));
			Assert.That(state.Modules.Single().Debt, Is.EqualTo(20));

			OrderState next = state.Orders.First(item => item.Stage == OrderStage.Offered && item.TemplateId is 1 or 3);
			RecipePreview reuse = simulation.PreviewRecipe(next.TemplateId, rush: false, reuse: true);
			RecipePreview fresh = simulation.PreviewRecipe(next.TemplateId, rush: false, reuse: false);
			Assert.That(reuse.Reused, Is.EqualTo(Capability.Slots));
			Assert.That(reuse.SavedWork, Is.EqualTo(fresh.DevelopmentWork / 5));
			Assert.That(reuse.ExpectedQuality, Is.LessThan(fresh.ExpectedQuality));

			CompanyState scratch = JsonUtility.FromJson<CompanyState>(JsonUtility.ToJson(state));
			Assert.That(simulation.Accept(next.Id, rush: false, reuse: true), Is.True);
			CompanySimulation scratchSimulation = new(scratch);
			Assert.That(scratchSimulation.Accept(next.Id, rush: false, reuse: false), Is.True);
			simulation.Advance(3000);
			scratchSimulation.Advance(3000);
			FinanceTransaction release =
				state.Finance.Transactions.Single(item => item.ProjectId == next.Id && item.Reason == CashReason.Release);
			FinanceTransaction scratchRelease =
				scratch.Finance.Transactions.Single(item => item.ProjectId == next.Id && item.Reason == CashReason.Release);
			Assert.That(release.At, Is.LessThan(scratchRelease.At));
			Assert.That(next.PlatformModules, Is.EqualTo(Capability.Slots | Capability.Reminders));
			Assert.That(
				scratch.Orders.Single(item => item.Id == next.Id).PlatformModules,
				Is.EqualTo(Capability.Reminders)
			);
		}

		[Test]
		public void HighDebtReworkCanBeRecoveredByRebuildingTheRecipe()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Advance(338);
			state.Modules.Single().Debt = 100;
			OrderState next = state.Orders.First(item => item.Stage == OrderStage.Offered && item.TemplateId is 1 or 3);
			simulation.Accept(next.Id);
			simulation.Advance(1000);
			Assert.That(next.Stage, Is.EqualTo(OrderStage.Rework));
			Assert.That(simulation.RebuildRecipe(next.Id), Is.True);
			Assert.That(next.Stage, Is.EqualTo(OrderStage.Development));
			simulation.Advance(1000);
			Assert.That(next.Stage, Is.EqualTo(OrderStage.Released));
		}
	}
}