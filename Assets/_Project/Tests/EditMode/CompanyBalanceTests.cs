using System;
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
			Assert.That(simulation.MonthlySalary(1), Is.EqualTo(275));
			Assert.That(simulation.MonthlyRentCost, Is.EqualTo(320));
			Assert.That(simulation.FurniturePrice(FurnitureKind.QaStand), Is.EqualTo(775));
			Assert.That(simulation.FurnitureSaleValue(1000), Is.EqualTo(400));
			Assert.That(simulation.TrainingDurationSeconds(hasMentor: false), Is.EqualTo(90));
			Assert.That(simulation.TrainingDurationSeconds(hasMentor: true), Is.EqualTo(78));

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

		private static ContentRegistry CreateCatalog()
		{
			OfficeContentDefinition garage = new(
				"garage", "office.garage", "indie", true, 9, 6, 0, 320, 6, 0, 4, 2, 1, 0
			);
			FurnitureContentDefinition qaStand = new(
				"qa_stand", "furniture.qa_stand", "indie", true, 775, 1, 2, 0, 1, 0, 0, 1, 10000, 0, 0,
				"furniture.qa_stand", FurnitureApproachSide.South, true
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
				new[] { qaStand },
				Array.Empty<FurnitureEffectContentDefinition>(),
				Array.Empty<StartingFurnitureContentDefinition>(),
				Array.Empty<StartingEmployeeContentDefinition>(),
				Array.Empty<WorkPackageContentDefinition>(),
				values
			);
		}
	}
}