using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class EmployeeWellbeingTests
	{
		[Test]
		public void BalanceTargetsInitializeEmployeeMotivationAndBoundWorkFactors()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(0, 42, balance);

			Assert.That(balance.StartingMotivation, Is.EqualTo(80));
			Assert.That(balance.StartingFatigue, Is.Zero);
			Assert.That(state.Employees.All(item => item.Motivation == 80 && item.Fatigue == 0), Is.True);
			Assert.That(balance.MotivationFactorBasisPoints(0), Is.EqualTo(6000));
			Assert.That(balance.MotivationFactorBasisPoints(100), Is.EqualTo(11000));
			Assert.That(balance.FatigueFactorBasisPoints(0), Is.EqualTo(10000));
			Assert.That(balance.FatigueFactorBasisPoints(100), Is.EqualTo(6000));
		}

		[Test]
		public void SchemaElevenMigrationInitializesWellbeingAndClearsUnpersistedCrunch()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(0, 42, balance);
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);
			state.Schema = 11;
			state.CrunchEndsAt = 20;
			worker.Motivation = 10;
			worker.Fatigue = 90;
			worker.Resting = true;
			worker.WorkedThisWeek = true;
			worker.CrunchWorkedThisWeek = true;

			CompanySimulation.Upgrade(state, balance.RescueRules, balance);

			Assert.That(state.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(state.CrunchEndsAt, Is.Zero);
			Assert.That(worker.Motivation, Is.EqualTo(80));
			Assert.That(worker.Fatigue, Is.Zero);
			Assert.That(worker.Resting, Is.False);
			Assert.That(worker.WorkedThisWeek, Is.False);
			Assert.That(worker.CrunchWorkedThisWeek, Is.False);
		}

		[Test]
		public void LowMotivationAndHighFatigueReduceAssignedWorkRate()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			(CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order) normal =
				CreateAssignedWorker(balance, motivation: 80, fatigue: 0);
			(CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order) tired =
				CreateAssignedWorker(balance, motivation: 0, fatigue: 100);
			long normalRemaining = normal.Order.RemainingWork;
			long tiredRemaining = tired.Order.RemainingWork;

			normal.Simulation.Advance(1);
			tired.Simulation.Advance(1);

			Assert.That(normalRemaining - normal.Order.RemainingWork,
				Is.GreaterThan(tiredRemaining - tired.Order.RemainingWork));
		}

		[Test]
		public void WorkAndTeamCrunchApplyWeeklyCostsAndCrunchExpires()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			(CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order) normal =
				CreateAssignedWorker(balance);
			(CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order) crunch =
				CreateAssignedWorker(balance);
			long normalWork = normal.Order.RemainingWork;
			long crunchWork = crunch.Order.RemainingWork;

			Assert.That(crunch.Simulation.ExecuteCommand(new SetTeamCrunchCommand(true)).Succeeded, Is.True);
			Assert.That(crunch.State.CrunchEndsAt, Is.EqualTo(2L * balance.SecondsPerWeek));
			Assert.That(crunch.Simulation.ExecuteCommand(new SetTeamCrunchCommand(true)).Succeeded, Is.False);
			Assert.That(crunch.State.CrunchEndsAt, Is.EqualTo(2L * balance.SecondsPerWeek));

			normal.Simulation.Advance(1);
			crunch.Simulation.Advance(1);
			Assert.That(normalWork - normal.Order.RemainingWork, Is.GreaterThan(0));
			Assert.That(crunchWork - crunch.Order.RemainingWork, Is.GreaterThan(normalWork - normal.Order.RemainingWork));
			Assert.That(crunch.Worker.Fatigue, Is.Zero);
			Assert.That(crunch.Worker.Motivation, Is.EqualTo(80));

			crunch.Simulation.Advance(balance.SecondsPerWeek - 1);
			Assert.That(crunch.Worker.Fatigue, Is.EqualTo(10));
			Assert.That(crunch.Worker.Motivation, Is.EqualTo(72));
			crunch.Simulation.Advance(balance.SecondsPerWeek);
			Assert.That(crunch.Worker.Fatigue, Is.EqualTo(20));
			Assert.That(crunch.Worker.Motivation, Is.EqualTo(64));
			Assert.That(crunch.State.CrunchEndsAt, Is.Zero);

			crunch.Simulation.Advance(balance.SecondsPerWeek);
			Assert.That(crunch.Worker.Fatigue, Is.EqualTo(25));
			Assert.That(crunch.Worker.Motivation, Is.EqualTo(64));
		}

		[Test]
		public void RestPausesAssignedWorkUntilFatigueReachesZeroThenResumesIt()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			(CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order) scenario =
				CreateAssignedWorker(balance, fatigue: 25);
			long remainingWork = scenario.Order.RemainingWork;

			Assert.That(scenario.Simulation.ExecuteCommand(new SetEmployeeRestingCommand(scenario.Worker.Id, true)).Succeeded, Is.True);
			scenario.Simulation.Advance(balance.SecondsPerWeek);
			Assert.That(scenario.Order.RemainingWork, Is.EqualTo(remainingWork));
			Assert.That(scenario.Worker.Fatigue, Is.EqualTo(5));
			Assert.That(scenario.Worker.Resting, Is.True);

			scenario.Simulation.Advance(balance.SecondsPerWeek);
			Assert.That(scenario.Worker.Fatigue, Is.Zero);
			Assert.That(scenario.Worker.Resting, Is.False);
			scenario.Simulation.Advance(1);
			Assert.That(scenario.Order.RemainingWork, Is.LessThan(remainingWork));
		}

		[Test]
		public void WorkAndCrunchClampMotivationAndFatigueToTheirBounds()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			(CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order) scenario =
				CreateAssignedWorker(balance, motivation: 5, fatigue: 95);

			Assert.That(scenario.Simulation.ExecuteCommand(new SetTeamCrunchCommand(true)).Succeeded, Is.True);
			scenario.Simulation.Advance(balance.SecondsPerWeek);

			Assert.That(scenario.Worker.Motivation, Is.Zero);
			Assert.That(scenario.Worker.Fatigue, Is.EqualTo(100));
		}

		[Test]
		public void RestAndCrunchRejectInvalidRequestsWithoutChangingState()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(0, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);

			Assert.That(simulation.ExecuteCommand(new SetTeamCrunchCommand(true)).Succeeded, Is.False);
			Assert.That(state.CrunchEndsAt, Is.Zero);
			Assert.That(simulation.ExecuteCommand(new SetEmployeeRestingCommand(worker.Id, true)).Succeeded, Is.False);
			Assert.That(worker.Resting, Is.False);
			Assert.That(simulation.ExecuteCommand(new SetEmployeeRestingCommand(999, true)).Succeeded, Is.False);
		}

		private static (CompanyState State, CompanySimulation Simulation, EmployeeState Worker, OrderState Order)
			CreateAssignedWorker(CompanyBalance balance, int motivation = 80, int fatigue = 0)
		{
			CompanyState state = CompanySimulation.Create(0, 42, balance);
			EmployeeState worker = state.Employees.Single(item => item.Id == 1);
			state.Employees.RemoveAll(item => item.Id != worker.Id);
			worker.Motivation = motivation;
			worker.Fatigue = fatigue;
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			OrderState order = state.Orders.Single(item => item.Id == 1);

			Assert.That(simulation.Accept(order.Id), Is.True);
			order.RemainingWork = 100000;
			Assert.That(simulation.Assign(worker.Id, order.Id), Is.True);
			return (state, simulation, worker, order);
		}
	}
}