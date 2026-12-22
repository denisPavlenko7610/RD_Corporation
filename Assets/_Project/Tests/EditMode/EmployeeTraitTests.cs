using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class EmployeeTraitTests
	{
		[Test]
		public void GameDataTraitsAreImportedAndStartingEmployeesUseTheirTraitIds()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			Assert.That(registry.Traits, Has.Count.EqualTo(12));
			Assert.That(registry.DemoTraits.Select(item => item.Id), Is.EquivalentTo(new[]
			{
				"mentor", "perfectionist", "prototyper", "quiet", "social", "adaptive"
			}));
			CompanyBalance balance = new(registry);
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			Assert.That(state.Employees.Single(item => item.Id == 1).TraitId, Is.EqualTo("adaptive"));
			Assert.That(state.Employees.Single(item => item.Id == 2).TraitId, Is.EqualTo("prototyper"));
			Assert.That(balance.MentorCapacityCostBasisPoints, Is.EqualTo(2000));

			CompanyState repeated = CompanySimulation.Create(1000, 42, balance);
			Assert.That(repeated.Candidates.Select(item => item.TraitId), Is.EqualTo(state.Candidates.Select(item => item.TraitId)));
			Assert.That(state.Candidates.All(item => registry.DemoTraits.Any(trait => trait.Id == item.TraitId)), Is.True);
		}

		[Test]
		public void TraitWorkBonusesUseTheirConfiguredPackagesAndRoleRates()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			EmployeeState adaptive = new()
			{
				DefinitionId = 1,
				Role = EmployeeRole.Generalist,
				TraitId = "adaptive"
			};
			Assert.That(registry.TryGetRole("generalist", out RoleContentDefinition generalist), Is.True);
			int researchRate = generalist.WorkRateBasisPoints("research") / 100;
			int adaptiveBonus = EmployeeCatalog.TraitWorkRateBonusBasisPoints(adaptive, "research", registry);
			Assert.That(adaptiveBonus, Is.EqualTo(researchRate is > 0 and < 100 ? 500 : 0));

			EmployeeState prototyper = new()
			{
				DefinitionId = 4,
				Role = EmployeeRole.Designer,
				TraitId = "prototyper"
			};
			Assert.That(EmployeeCatalog.TraitWorkRateBonusBasisPoints(prototyper, "design", registry), Is.EqualTo(1000));
			Assert.That(EmployeeCatalog.TraitWorkRateBonusBasisPoints(prototyper, "research", registry), Is.Zero);
		}

		[Test]
		public void MentorshipReservesCapacityAndReducesTheMentorsWorkRate()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState mentoredState = CompanySimulation.Create(1000, 42, balance);
			EmployeeState mentor = mentoredState.Employees.Single(item => item.Id == 1);
			EmployeeState trainee = mentoredState.Employees.Single(item => item.Id == 2);
			mentor.TraitId = "mentor";
			CompanySimulation mentoredSimulation = new(mentoredState, balance.RescueRules, balance);
			OrderState mentoredOrder = mentoredState.Orders.Single(item => item.Id == 1);
			Assert.That(mentoredSimulation.Accept(mentoredOrder.Id), Is.True);
			mentoredOrder.RemainingWork = 100000;
			Assert.That(mentoredSimulation.Assign(mentor.Id, mentoredOrder.Id), Is.True);
			Assert.That(mentoredSimulation.ExecuteCommand(new TrainEmployeeCommand(trainee.Id)).Succeeded, Is.True);
			Assert.That(trainee.MentorId, Is.EqualTo(mentor.Id));
			Assert.That(trainee.TrainingEndsAt, Is.EqualTo(78));
			mentoredSimulation.Advance(1);
			long mentoredWork = 100000 - mentoredOrder.RemainingWork;

			CompanyState unmentoredState = CompanySimulation.Create(1000, 42, balance);
			EmployeeState unmentoredWorker = unmentoredState.Employees.Single(item => item.Id == 1);
			unmentoredWorker.TraitId = "mentor";
			unmentoredState.Employees.RemoveAll(item => item.Id != unmentoredWorker.Id);
			CompanySimulation unmentoredSimulation = new(unmentoredState, balance.RescueRules, balance);
			OrderState unmentoredOrder = unmentoredState.Orders.Single(item => item.Id == 1);
			Assert.That(unmentoredSimulation.Accept(unmentoredOrder.Id), Is.True);
			unmentoredOrder.RemainingWork = 100000;
			Assert.That(unmentoredSimulation.Assign(unmentoredWorker.Id, unmentoredOrder.Id), Is.True);
			unmentoredSimulation.Advance(1);
			long unmentoredWork = 100000 - unmentoredOrder.RemainingWork;

			Assert.That(mentoredWork, Is.EqualTo(unmentoredWork * 8000 / 10000));

			for (int employeeId = 3; employeeId <= 7; employeeId++)
			{
				mentoredState.Employees.Add(new EmployeeState
				{
					Id = employeeId,
					DefinitionId = 2,
					DeskId = trainee.DeskId,
					Name = $"Trainee {employeeId}",
					AvatarId = "avatar_1",
					TraitId = "adaptive",
					Role = EmployeeRole.Programmer,
					Skill = 1,
					Salary = 350
				});
			}

			for (int employeeId = 3; employeeId <= 6; employeeId++)
				Assert.That(mentoredSimulation.Train(employeeId), Is.True);

			Assert.That(mentoredState.Employees.Where(item => item.Id is >= 2 and <= 6)
				.All(item => item.MentorId == mentor.Id), Is.True);
			Assert.That(mentoredSimulation.Train(7), Is.True);
			Assert.That(mentoredState.Employees.Single(item => item.Id == 7).MentorId, Is.Zero);
			Assert.That(mentoredState.Employees.Single(item => item.Id == 7).TrainingEndsAt, Is.EqualTo(91));
		}
	}
}