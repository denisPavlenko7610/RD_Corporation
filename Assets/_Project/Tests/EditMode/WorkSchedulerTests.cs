using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class WorkSchedulerTests
	{
		[Test]
		public void HigherPriorityOrderGetsTheWorkerAndStableIdBreaksTies()
		{
			(CompanyState state, CompanySimulation simulation, OrderState first, OrderState second) = CreateTwoActiveOrders();
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);
			state.Employees.RemoveAll(item => item.Id != worker.Id);
			Assert.That(simulation.ExecuteCommand(new SetOrderPriorityCommand(second.Id, 2)).Succeeded, Is.True);
			Assert.That(simulation.Assign(worker.Id, 0), Is.True);

			AdvanceReport prioritized = simulation.Advance(1);

			Assert.That(prioritized.Workers.Single(item => item.EmployeeId == worker.Id).OrderId, Is.EqualTo(second.Id));
			Assert.That(prioritized.Blocked.Single(item => item.OrderId == first.Id).Reason, Is.EqualTo(BlockReason.Queue));

			Assert.That(simulation.ExecuteCommand(new SetOrderPriorityCommand(first.Id, 1)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new SetOrderPriorityCommand(second.Id, 1)).Succeeded, Is.True);
			AdvanceReport tied = simulation.Advance(1);

			Assert.That(tied.Workers.Single(item => item.EmployeeId == worker.Id).OrderId, Is.EqualTo(first.Id));
			Assert.That(tied.Blocked.Single(item => item.OrderId == second.Id).Reason, Is.EqualTo(BlockReason.Queue));
		}

		[Test]
		public void ManualPinReservesWorkerForPinnedOrderWhileAutoPoolServesOtherWork()
		{
			(CompanyState state, CompanySimulation simulation, OrderState first, OrderState second) = CreateTwoActiveOrders();
			EmployeeState pinnedWorker = state.Employees.Single(item => item.Id == 1);
			EmployeeState pooledWorker = state.Employees.Single(item => item.Id == 2);
			pinnedWorker.Role = EmployeeRole.Generalist;
			pooledWorker.Role = EmployeeRole.Generalist;
			first.Stage = OrderStage.Development;
			second.Stage = OrderStage.Development;
			Assert.That(simulation.ExecuteCommand(new AssignEmployeeCommand(pinnedWorker.Id, first.Id)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new AssignEmployeeCommand(pooledWorker.Id, 0)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new SetOrderPriorityCommand(second.Id, 2)).Succeeded, Is.True);

			AdvanceReport report = simulation.Advance(1);

			Assert.That(report.Workers, Has.Length.EqualTo(2));
			Assert.That(report.Workers.Single(item => item.EmployeeId == pinnedWorker.Id).OrderId, Is.EqualTo(first.Id));
			Assert.That(report.Workers.Single(item => item.EmployeeId == pooledWorker.Id).OrderId, Is.EqualTo(second.Id));
			Assert.That(report.Workers.Select(item => item.EmployeeId).Distinct().Count(), Is.EqualTo(2));
		}

		[Test]
		public void IneligibleWorkersAreSkippedWithoutDoubleBooking()
		{
			(CompanyState state, CompanySimulation simulation, OrderState first, OrderState second) = CreateTwoActiveOrders();
			EmployeeState restedWorker = state.Employees.Single(item => item.Id == 1);
			EmployeeState busyWorker = state.Employees.Single(item => item.Id == 2);
			state.Employees.RemoveAll(item => item.Id != restedWorker.Id && item.Id != busyWorker.Id);
			first.Stage = OrderStage.Development;
			second.Stage = OrderStage.Development;
			Assert.That(simulation.Assign(restedWorker.Id, 0), Is.True);
			Assert.That(simulation.Assign(busyWorker.Id, 0), Is.True);
			restedWorker.Resting = true;

			AdvanceReport report = simulation.Advance(1);

			Assert.That(report.Workers.Count(item => item.EmployeeId == busyWorker.Id), Is.EqualTo(1));
			Assert.That(report.Workers.Single(item => item.EmployeeId == busyWorker.Id).OrderId, Is.EqualTo(first.Id));
			Assert.That(report.Workers.Any(item => item.EmployeeId == restedWorker.Id), Is.False);
			Assert.That(report.Blocked.Single(item => item.OrderId == second.Id).Reason, Is.EqualTo(BlockReason.Queue));
			Assert.That(report.FreeWorkers, Is.EqualTo(0));
		}

		[Test]
		public void VerificationRequiresQaResourceAndWorkerIsNotDoubleBooked()
		{
			(CompanyState state, CompanySimulation simulation, OrderState verification, OrderState development) = CreateTwoActiveOrders();
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);
			state.Employees.RemoveAll(item => item.Id != worker.Id);
			state.HasQaStand = false;
			state.Furniture.RemoveAll(item => item.Kind == FurnitureKind.QaStand);

			verification.Stage = OrderStage.Verification;
			verification.RemainingWork = 100;
			development.Stage = OrderStage.Development;
			Assert.That(simulation.Assign(worker.Id, 0), Is.True);

			AdvanceReport report = simulation.Advance(1);

			Assert.That(report.Blocked.Single(item => item.OrderId == verification.Id).Reason, Is.EqualTo(BlockReason.QaStand));
			Assert.That(report.Workers.Single(item => item.EmployeeId == worker.Id).OrderId, Is.EqualTo(development.Id));
			Assert.That(report.Workers.Count(item => item.EmployeeId == worker.Id), Is.EqualTo(1));
		}

		[Test]
		public void VerificationOrdersDoNotOverbookSingleQaStand()
		{
			(CompanyState state, CompanySimulation simulation, OrderState first, OrderState second) = CreateTwoActiveOrders();
			EmployeeState firstWorker = state.Employees.Single(item => item.Id == 1);
			EmployeeState secondWorker = state.Employees.Single(item => item.Id == 2);
			firstWorker.Role = EmployeeRole.Generalist;
			secondWorker.Role = EmployeeRole.Generalist;
			first.Stage = OrderStage.Verification;
			second.Stage = OrderStage.Verification;
			first.RemainingWork = 100000;
			second.RemainingWork = 100000;
			state.Furniture.Add(new FurnitureState
			{
				Id = state.NextFurnitureId++,
				Kind = FurnitureKind.QaStand,
				DefinitionId = "qa_stand",
				X = 7,
				Z = 2
			});
			state.HasQaStand = true;
			Assert.That(state.Furniture.Count(item => item.Kind == FurnitureKind.QaStand), Is.EqualTo(1));
			Assert.That(simulation.Assign(firstWorker.Id, first.Id), Is.True);
			Assert.That(simulation.Assign(secondWorker.Id, second.Id), Is.True);

			AdvanceReport report = simulation.Advance(1);
			WorkerActivity[] verificationAssignments = report.Workers
				.Where(item => item.Stage == OrderStage.Verification)
				.ToArray();

			Assert.That(verificationAssignments, Has.Length.EqualTo(1));
			Assert.That(verificationAssignments[0].OrderId, Is.EqualTo(first.Id));
		}

		[Test]
		public void ReassigningWorkerPreservesOrderProgress()
		{
			(CompanyState state, CompanySimulation simulation, OrderState first, OrderState second) = CreateTwoActiveOrders();
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);
			state.Employees.RemoveAll(item => item.Id != worker.Id);
			first.RemainingWork = 100000;
			second.RemainingWork = 100000;
			Assert.That(simulation.Assign(worker.Id, first.Id), Is.True);

			simulation.Advance(1);

			int firstRemainingWork = first.RemainingWork;
			Assert.That(firstRemainingWork, Is.LessThan(100000));
			Assert.That(simulation.Assign(worker.Id, second.Id), Is.True);

			simulation.Advance(1);

			Assert.That(first.RemainingWork, Is.EqualTo(firstRemainingWork));
			Assert.That(second.RemainingWork, Is.LessThan(100000));
			Assert.That(simulation.Assign(worker.Id, first.Id), Is.True);

			simulation.Advance(1);

			Assert.That(first.RemainingWork, Is.LessThan(firstRemainingWork));
		}

		private static (CompanyState State, CompanySimulation Simulation, OrderState First, OrderState Second)
			CreateTwoActiveOrders()
		{
			CompanyState state = CompanySimulation.Create(0, 42);
			CompanySimulation simulation = new(state);
			OrderState first = state.Orders.Single(item => item.Stage == OrderStage.Offered);
			Assert.That(simulation.Accept(first.Id), Is.True);
			OrderState second = state.Orders.First(item => item.Stage == OrderStage.Offered);
			Assert.That(simulation.Accept(second.Id), Is.True);

			return (state, simulation, first, second);
		}
	}
}
