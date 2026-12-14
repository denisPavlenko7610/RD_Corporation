using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class CompanySimulationTests
	{
		[Test]
		public void StandardStartSettlesPayrollAndRentOncePerFourWeekMonth()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);

			Assert.That(state.Finance.OpeningCash, Is.EqualTo(6000));
			Assert.That(state.Finance.Cash, Is.EqualTo(6000));
			simulation.Advance(CompanySimulation.PeriodSeconds - 1);
			Assert.That(state.Finance.Transactions, Is.Empty);

			simulation.Advance(1);
			FinanceTransaction[] firstMonth = state.Finance.Transactions.ToArray();
			Assert.That(firstMonth.Select(item => item.Reason), Is.EqualTo(new[] { CashReason.Payroll, CashReason.Rent }));
			Assert.That(firstMonth.Select(item => item.Amount), Is.EqualTo(new long[] { -700, -250 }));
			Assert.That(firstMonth.All(item => item.At == CompanySimulation.PeriodSeconds), Is.True);
			Assert.That(state.Finance.Cash, Is.EqualTo(5050));
			Assert.That(state.Finance.Debt, Is.Zero);

			simulation.Advance(CompanySimulation.PeriodSeconds);
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Payroll), Is.EqualTo(2));
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Rent), Is.EqualTo(2));
			Assert.That(state.Finance.Cash, Is.EqualTo(4100));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void CandidateMarketIsSeededAndUsesIndependentCandidateIds()
		{
			CompanyState first = CompanySimulation.Create(1000, 42);
			CompanyState second = CompanySimulation.Create(1000, 42);

			Assert.That(first.Candidates.Count, Is.EqualTo(EmployeeCatalog.CandidateMarketSize));
			Assert.That(first.Candidates.Select(item => item.Id).Distinct().Count(), Is.EqualTo(first.Candidates.Count));
			Assert.That(first.Candidates.All(item => item.Id > 0 && item.Id < first.NextCandidateId), Is.True);
			Assert.That(first.Candidates.Select(item => (item.Id, item.DefinitionId, item.Name, item.AvatarId, item.Role, item.Skill, item.Salary, item.Fee)),
				Is.EqualTo(second.Candidates.Select(item => (item.Id, item.DefinitionId, item.Name, item.AvatarId, item.Role, item.Skill, item.Salary, item.Fee))));
			Assert.That(first.RandomCursors.Single(item => item.Stream == RandomStream.People).Cursor, Is.GreaterThan(0));
		}

		[Test]
		public void UnpaidMonthlyExpensesRemainVisibleAsDebtWithoutNegativeCash()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Finance.OpeningCash = 100;
			state.Finance.Cash = 100;
			CompanySimulation simulation = new(state);

			simulation.Advance(CompanySimulation.PeriodSeconds);

			CompanyQuerySnapshot snapshot = CompanyQuerySnapshot.Create(0, state, new AdvanceReport(), simulation);
			Assert.That(snapshot.Cash, Is.Zero);
			Assert.That(snapshot.Debt, Is.EqualTo(850));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void ReceiptsRepayAQuarterOfDebtWithWholeCreditRoundingAndDebtCap()
		{
			FinanceState finance = new();
			FinanceSystem.Initialize(finance, 0);
			FinanceSystem.Charge(finance, 10, CashReason.Rent, 0, 0, CompanySimulation.PeriodSeconds);

			Assert.That(finance.Cash, Is.Zero);
			Assert.That(finance.Debt, Is.EqualTo(10));
			FinanceSystem.Receive(finance, 3, CashReason.Subscription, 1, 1, CompanySimulation.PeriodSeconds);
			Assert.That(finance.Cash, Is.EqualTo(3));
			Assert.That(finance.Debt, Is.EqualTo(10));
			Assert.That(finance.Payments, Is.Zero);

			FinanceSystem.Receive(finance, 5, CashReason.Subscription, 1, 2, CompanySimulation.PeriodSeconds);
			Assert.That(finance.Cash, Is.EqualTo(7));
			Assert.That(finance.Debt, Is.EqualTo(9));
			Assert.That(finance.Transactions.Last().Amount, Is.EqualTo(-1));
			Assert.That(finance.Transactions.Last().Reason, Is.EqualTo(CashReason.DebtPayment));

			FinanceSystem.Receive(finance, 100, CashReason.FurnitureSale, 0, 3, CompanySimulation.PeriodSeconds);
			Assert.That(finance.Cash, Is.EqualTo(98));
			Assert.That(finance.Debt, Is.Zero);
			Assert.That(finance.Receipts, Is.EqualTo(108));
			Assert.That(finance.Payments, Is.EqualTo(10));
			Assert.That(FinanceSystem.IsValid(finance), Is.True);
		}

		[Test]
		public void AffordabilityAllowsExactBalanceAndRejectsOverspendAtZeroCash()
		{
			FinanceState finance = new();
			FinanceSystem.Initialize(finance, 5);

			Assert.That(FinanceSystem.CanSpend(finance, 5), Is.True);
			Assert.That(FinanceSystem.CanSpend(finance, 6), Is.False);
			Assert.That(FinanceSystem.CanSpend(finance, 0), Is.True);
			Assert.That(FinanceSystem.CanSpend(finance, -1), Is.False);
			Assert.That(FinanceSystem.CanSpend(null, 0), Is.False);

			FinanceSystem.Spend(finance, 5, CashReason.Equipment, 0, 0, CompanySimulation.PeriodSeconds);

			Assert.That(finance.Cash, Is.Zero);
			Assert.That(FinanceSystem.CanSpend(finance, 0), Is.True);
			Assert.That(FinanceSystem.CanSpend(finance, 1), Is.False);
			Assert.That(FinanceSystem.IsValid(finance), Is.True);
		}

		[Test]
		public void FinanceForecastComparesActualAndProjectedFlowsWithoutMutatingState()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			OrderState client = state.Orders.Single(item => item.Id == 1);
			client.Stage = OrderStage.Released;
			new CompanySimulation(state).Advance(CompanySimulation.PeriodSeconds);
			state.Employees.Add(new EmployeeState { Id = state.NextEmployeeId++, DefinitionId = 3 });
			string before = JsonUtility.ToJson(state);

			CompanyFinanceForecast forecast = FinanceForecast(state, 4);

			Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));
			Assert.That(forecast.HorizonSeconds, Is.EqualTo(CompanySimulation.PeriodSeconds));
			Assert.That(forecast.HasActualOperatingPeriod, Is.True);
			Assert.That(forecast.ActualOperatingProfit, Is.EqualTo(-890));
			Assert.That(forecast.MonthlySubscriptionIncome, Is.EqualTo(60));
			Assert.That(forecast.MonthlyPayroll, Is.EqualTo(790));
			Assert.That(forecast.MonthlyRent, Is.EqualTo(CompanySimulation.MonthlyRent));
			Assert.That(forecast.ProjectedMonthlyOperatingProfit, Is.EqualTo(-980));
			Assert.That(forecast.OperatingProfitVariance, Is.EqualTo(90));
			Assert.That(forecast.ProjectedSettlements, Is.EqualTo(1));
			Assert.That(forecast.ProjectedReceipts, Is.EqualTo(60));
			Assert.That(forecast.ProjectedExpenses, Is.EqualTo(1040));
			Assert.That(forecast.ProjectedCash, Is.EqualTo(4130));
			Assert.That(forecast.Assumptions, Does.Contain("futureSalesAndContractsExcluded"));
			Assert.That(forecast.Assumptions, Does.Contain("activeSubscriptionsAssumeSupportContinues"));
		}

		[Test]
		public void FinanceForecastReportsRunwayOnlyWithinItsSelectedHorizon()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			FinanceSystem.Initialize(state.Finance, 1000);

			CompanyFinanceForecast shortForecast = FinanceForecast(state, 4);
			CompanyFinanceForecast longForecast = FinanceForecast(state, 12);

			Assert.That(shortForecast.ProjectedSettlements, Is.EqualTo(1));
			Assert.That(shortForecast.ProjectedCash, Is.EqualTo(50));
			Assert.That(shortForecast.CashRunwaySeconds, Is.Null);
			Assert.That(shortForecast.RunwayBeyondHorizon, Is.True);
			Assert.That(longForecast.ProjectedSettlements, Is.EqualTo(3));
			Assert.That(longForecast.ProjectedCash, Is.Zero);
			Assert.That(longForecast.ProjectedDebt, Is.EqualTo(1850));
			Assert.That(longForecast.CashRunwaySeconds, Is.EqualTo(2 * CompanySimulation.PeriodSeconds));
			Assert.That(longForecast.RunwayBeyondHorizon, Is.False);
			Assert.Throws<ArgumentOutOfRangeException>(() => FinanceForecast(state, 13));
		}

		[Test]
		public void FinanceForecastExcludesSubscriptionsPausedForSupportBacklog()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			OrderState client = state.Orders.Single(item => item.Id == 1);
			client.Stage = OrderStage.Released;
			client.SupportBacklog = 100000;

			CompanyFinanceForecast forecast = FinanceForecast(state, 4);

			Assert.That(forecast.MonthlySubscriptionIncome, Is.Zero);
			Assert.That(forecast.PausedSubscriptions, Is.EqualTo(1));
		}

		[Test]
		public void FinanceForecastAppliesDebtRepaymentBeforeMonthlyExpenses()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			FinanceSystem.Initialize(state.Finance, 0);
			FinanceSystem.Charge(state.Finance, 100, CashReason.Rent, 0, 0, CompanySimulation.PeriodSeconds);
			FinanceSystem.Receive(state.Finance, 400, CashReason.Advance, 1, 0, CompanySimulation.PeriodSeconds);
			FinanceSystem.Charge(state.Finance, 300, CashReason.Rent, 0, 0, CompanySimulation.PeriodSeconds);
			FinanceSystem.Charge(state.Finance, 50, CashReason.Rent, 0, 0, CompanySimulation.PeriodSeconds);
			state.Orders.Single(item => item.Id == 1).Stage = OrderStage.Released;

			CompanyFinanceForecast forecast = FinanceForecast(state, 4);

			Assert.That(state.Finance.Cash, Is.Zero);
			Assert.That(state.Finance.Debt, Is.EqualTo(50));
			Assert.That(forecast.ProjectedReceipts, Is.EqualTo(60));
			Assert.That(forecast.ProjectedDebtPayments, Is.EqualTo(15));
			Assert.That(forecast.ProjectedCash, Is.Zero);
			Assert.That(forecast.ProjectedDebt, Is.EqualTo(940));
		}

		private static CompanyFinanceForecast FinanceForecast(CompanyState state, int horizonWeeks)
		{
			SimulationTimeConfig config = Resources.Load<SimulationTimeConfig>("SimulationTimeConfig");
			return CompanyFinanceForecaster.Estimate(
				state,
				horizonWeeks,
				config.SecondsPerWeek,
				config.LongForecastWeeks
			);
		}

		[Test]
		public void SchemaSevenFinanceTransactionsAreRebucketedWithoutChangingIdsOrBalances()
		{
			CompanyState original = CompanySimulation.Create(1000, 42);
			FinanceSystem.Receive(original.Finance, 500, CashReason.Subscription, 1, 600, 600);
			FinanceSystem.Spend(original.Finance, 250, CashReason.Rent, 0, 600, 600);
			original.GameSeconds = 600;
			original.Schema = CompanySimulation.FinanceSchema;

			CompanyState migrated = CompanyStateDto.FromState(original).ToState();
			long[] transactionIds = migrated.Finance.Transactions.Select(item => item.Id).ToArray();
			CompanySimulation.Upgrade(migrated);

			Assert.That(migrated.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(migrated.Finance.Transactions.Select(item => item.Id), Is.EqualTo(transactionIds));
			Assert.That(migrated.Finance.Transactions.Select(item => item.PeriodId), Is.All.EqualTo(7));
			Assert.That(migrated.Finance.OpeningCash, Is.EqualTo(CompanySimulation.StartingCash));
			Assert.That(migrated.Finance.Cash, Is.EqualTo(CompanySimulation.StartingCash + 250));
			Assert.That(migrated.Finance.Receipts, Is.EqualTo(500));
			Assert.That(migrated.Finance.Payments, Is.EqualTo(250));
			Assert.That(FinanceSystem.IsValid(migrated.Finance), Is.True);
		}

		[Test]
		public void SchemaEightMigrationPreservesRescueCooldownFromTheLastPayout()
		{
			CompanyState original = CompanySimulation.Create(1000, 42);
			original.Employees.Clear();
			FinanceSystem.Initialize(original.Finance, 0);
			RescueRules rescueRules = SimulationTimeConfig.Load().RescueRules;
			CompanySimulation simulation = new(original, rescueRules);
			simulation.Advance(1);
			OrderState rescue = original.Orders.Single(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered);
			Assert.That(simulation.Accept(rescue.Id), Is.True);
			simulation.Advance(72);
			long payoutAt = original.Finance.Transactions.Single(entry => entry.Reason == CashReason.Release).At;
			original.Schema = 8;
			CompanyState migrated = CompanyStateDto.FromState(original).ToState();
			migrated.RestructuringEndsAt = 0;
			migrated.RescueCooldownEndsAt = 0;
			migrated.RescuesThisCrisis = 0;
			CompanySimulation.Upgrade(migrated, rescueRules);

			Assert.That(migrated.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(migrated.RescueCooldownEndsAt, Is.EqualTo(payoutAt + rescueRules.CooldownSeconds));
			FinanceSystem.Initialize(migrated.Finance, 0);
			CompanySimulation resumed = new(migrated, rescueRules);
			resumed.Advance(1);
			Assert.That(migrated.Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.False);
			resumed.Advance(checked((int)(migrated.RescueCooldownEndsAt - migrated.GameSeconds)));
			Assert.That(migrated.Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.True);
		}

		[Test]
		public void FirstOrderWaitsForQaThenPaysExactlyOnce()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Accept(1), Is.True);
			Assert.That(simulation.Accept(1), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(6400));

			AdvanceReport blocked = simulation.Advance(225);
			Assert.That(state.Orders[0].Stage, Is.EqualTo(OrderStage.Verification));
			Assert.That(blocked.Blocked.Single().Reason, Is.EqualTo(BlockReason.QaStand));
			Assert.That(simulation.BuyQaStand(), Is.True);
			Assert.That(simulation.BuyQaStand(), Is.False);

			Assert.That(simulation.Advance(112).Released, Is.Empty);
			Assert.That(simulation.Advance(1).Released, Is.EqualTo(new[] { 1 }));
			Assert.That(simulation.Advance(1).Released, Is.Empty);
			Assert.That(state.Finance.Cash, Is.EqualTo(3350));
			Assert.That(state.Reputation, Is.EqualTo(3));
			Assert.That(state.Finance.Transactions.Count(entry => entry.Reason == CashReason.Release), Is.EqualTo(1));
		}

		[Test]
		public void ReceiptOverflowDoesNotWrapCashOrPartiallyAcceptAnOrder()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Finance.OpeningCash = long.MaxValue;
			state.Finance.Cash = long.MaxValue;
			CompanySimulation simulation = new(state);

			Assert.That(simulation.Accept(1), Is.False);
			Assert.That(state.Finance.Cash, Is.EqualTo(long.MaxValue));
			Assert.That(state.Finance.Receipts, Is.Zero);
			Assert.That(state.Finance.Transactions, Is.Empty);
			Assert.That(state.Orders[0].Stage, Is.EqualTo(OrderStage.Offered));
		}

		[Test]
		public void FinanceTransactionsHaveUniqueIdsAndReconcileByProjectAndPeriod()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Accept(1), Is.True);
			simulation.Advance(CompanySimulation.PeriodSeconds);

			FinanceState finance = state.Finance;
			Assert.That(FinanceSystem.IsValid(finance), Is.True);
			Assert.That(finance.Transactions.Select(item => item.Id).Distinct().Count(), Is.EqualTo(finance.Transactions.Count));
			FinanceTransaction advance = finance.Transactions.Single(item => item.Reason == CashReason.Advance);
			FinanceTransaction payroll = finance.Transactions.Single(item => item.Reason == CashReason.Payroll);
			Assert.That(advance.ProjectId, Is.EqualTo(1));
			Assert.That(advance.PeriodId, Is.Zero);
			Assert.That(payroll.At, Is.EqualTo(CompanySimulation.PeriodSeconds));
			Assert.That(payroll.PeriodId, Is.EqualTo(1));
			int transactionCount = finance.Transactions.Count;
			simulation.Advance(1);
			Assert.That(finance.Transactions.Count, Is.EqualTo(transactionCount));
			Assert.That(finance.Cash, Is.GreaterThanOrEqualTo(0));
		}

		[Test]
		public void CheckedFinanceOperationsRejectOverflowWithoutPartialChanges()
		{
			FinanceState debt = new()
			{
				Cash = 0,
				Debt = long.MaxValue,
				Transactions = new()
			};
			Assert.Throws<System.OverflowException>(() => FinanceSystem.Charge(
				debt, 1, CashReason.Rent, 0, 0, CompanySimulation.PeriodSeconds
			));
			Assert.That(debt.Debt, Is.EqualTo(long.MaxValue));
			Assert.That(debt.Cash, Is.Zero);
			Assert.That(debt.Transactions, Is.Empty);

			FinanceState transactionIds = new()
			{
				OpeningCash = 100,
				Cash = 100,
				NextTransactionId = long.MaxValue,
				Transactions = new()
			};
			Assert.Throws<System.OverflowException>(() => FinanceSystem.Spend(
				transactionIds, 1, CashReason.Equipment, 0, 0, CompanySimulation.PeriodSeconds
			));
			Assert.That(transactionIds.Cash, Is.EqualTo(100));
			Assert.That(transactionIds.Payments, Is.Zero);
			Assert.That(transactionIds.Transactions, Is.Empty);
		}

		[Test]
		public void StageWorkMatchesTheRemainingWorkWhenEachStageStarts()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.BuyQaStand();
			simulation.Accept(1, rush: true);
			OrderState order = state.Orders[0];
			Assert.That(
				order.RemainingWork,
				Is.EqualTo(OrderCatalog.StageWork(order.TemplateId, OrderStage.Research, order.Rush, order.ReusedModules))
			);

			foreach (OrderStage stage in new[] { OrderStage.Development, OrderStage.Verification })
			{
				for (int second = 0; second < 1000 && order.Stage != stage; second++)
					simulation.Advance(1);

				Assert.That(order.Stage, Is.EqualTo(stage));
				Assert.That(
					order.RemainingWork,
					Is.EqualTo(OrderCatalog.StageWork(order.TemplateId, stage, order.Rush, order.ReusedModules))
				);
			}

			Assert.That(OrderCatalog.StageWork(order.TemplateId, OrderStage.Released, false, Capability.None), Is.Zero);
		}

		[TestCase(787, 1200, 3)]
		[TestCase(788, 960, 0)]
		public void DeadlineCountsReleaseAtTheExactSecondAsOnTime(int qaAt, long payout, int reputation)
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Finance.OpeningCash = 10000;
			state.Finance.Cash = 10000;
			CompanySimulation simulation = new(state);
			simulation.Accept(1);
			simulation.Advance(qaAt);
			simulation.BuyQaStand();
			simulation.Advance(113);

			Assert.That(state.Finance.Transactions.Single(entry => entry.Reason == CashReason.Release).Amount, Is.EqualTo(payout));
			Assert.That(state.Reputation, Is.EqualTo(reputation));
		}

		[Test]
		public void ReleaseAndSubscriptionPrecedePayrollAtThePeriodBoundary()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.Advance(40);
			simulation.Accept(1);
			simulation.Advance(487);
			simulation.BuyQaStand();
			simulation.Advance(112);

			Assert.That(state.GameSeconds, Is.EqualTo(639));
			Assert.That(state.Orders[0].Stage, Is.EqualTo(OrderStage.Verification));
			Assert.That(state.Finance.Transactions.Any(entry => entry.At == 640), Is.False);

			simulation.Advance(1);

			CashReason[] reasons = state.Finance.Transactions.Where(entry => entry.At == 640).Select(entry => entry.Reason).ToArray();
			CollectionAssert.Contains(reasons, CashReason.Release);
			CollectionAssert.Contains(reasons, CashReason.Subscription);
			CollectionAssert.Contains(reasons, CashReason.Payroll);
			CollectionAssert.Contains(reasons, CashReason.Rent);
			Assert.That(Array.IndexOf(reasons, CashReason.Release), Is.LessThan(Array.IndexOf(reasons, CashReason.Payroll)));
			Assert.That(Array.IndexOf(reasons, CashReason.Subscription), Is.LessThan(Array.IndexOf(reasons, CashReason.Payroll)));
			Assert.That(Array.IndexOf(reasons, CashReason.Payroll), Is.LessThan(Array.IndexOf(reasons, CashReason.Rent)));
			Assert.That(state.Notice.Kind, Is.EqualTo(OfficeEventKind.FirstRelease));
			Assert.That(FinanceSystem.IsValid(state.Finance), Is.True);
		}

		[Test]
		public void ContinuousAndOfflineAdvancementProduceTheSameSnapshot()
		{
			CompanyState online = CompanySimulation.Create(1000, 77);
			CompanySimulation simulation = new(online);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.Accept(2);
			simulation.Accept(3);
			Assert.That(simulation.Accept(4), Is.False);
			simulation.SetPriority(3, 2);

			CompanyState offline = JsonUtility.FromJson<CompanyState>(JsonUtility.ToJson(online));
			for (int time = 1001; time <= 4800; time++)
				simulation.AdvanceTo(time, offline: false);

			new CompanySimulation(offline).AdvanceTo(4800, offline: true);
			Assert.That(JsonUtility.ToJson(offline), Is.EqualTo(JsonUtility.ToJson(online)));
			Assert.That(offline.Orders.Count(order => order.Stage == OrderStage.Released), Is.EqualTo(3));
		}

		[Test]
		public void LongAbsenceConsumesItsWallClockTimestampOnlyOnce()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			AdvanceReport report = simulation.AdvanceTo(41000, offline: true);
			Assert.That(report.Seconds, Is.EqualTo(28800));
			Assert.That(report.SkippedSeconds, Is.EqualTo(11200));
			Assert.That(state.GameSeconds, Is.EqualTo(28800));
			Assert.That(state.Finance.Debt, Is.EqualTo(CompanySimulation.OfflineLimitSeconds / CompanySimulation.PeriodSeconds *
				(2 * 350 + CompanySimulation.MonthlyRent) - CompanySimulation.StartingCash));
			Assert.That(simulation.AdvanceTo(41000, offline: true).Seconds, Is.Zero);
			Assert.That(simulation.AdvanceTo(40900, offline: true).ClockRolledBack, Is.True);
			Assert.That(state.UtcSeconds, Is.EqualTo(41000));
			Assert.That(simulation.AdvanceTo(41001, offline: false).Seconds, Is.EqualTo(1));
		}

		[Test]
		public void EmptyTreasuryCanCancelBlockedWorkAndRecoverWithoutQa()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state, SimulationTimeConfig.Load().RescueRules);
			simulation.Accept(1);
			simulation.Advance(20 * 600);
			Assert.That(state.Finance.Cash, Is.Zero);
			Assert.That(simulation.BuyQaStand(), Is.False);
			long debt = state.Finance.Debt;
			Assert.That(simulation.Cancel(1), Is.True);
			Assert.That(state.Finance.Debt, Is.EqualTo(debt + 400));
			state.Employees.Clear();

			OrderState rescue = state.Orders.Single(order => OrderCatalog.Get(order.TemplateId).ClientKey == "rescue");
			Assert.That(simulation.Accept(rescue.Id), Is.True);
			simulation.Advance(72);
			Assert.That(state.Finance.Cash, Is.EqualTo(675));
			Assert.That(state.Finance.Debt, Is.EqualTo(debt + 175));
			Assert.That(simulation.BuyQaStand(), Is.True);
			Assert.That(state.Employees, Is.Empty);
			Assert.That(state.RescueCooldownEndsAt, Is.EqualTo(12000 + 16 * CompanySimulation.SecondsPerWeek));
			Assert.That(state.Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.False);
		}

		[Test]
		public void RescueCooldownDoesNotCreateAProfitableNoStaffCycle()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Employees.Clear();
			FinanceSystem.Initialize(state.Finance, 0);
			CompanySimulation simulation = new(state, SimulationTimeConfig.Load().RescueRules);
			simulation.Advance(1);

			OrderState firstRescue = state.Orders.Single(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered);
			Assert.That(simulation.Accept(firstRescue.Id), Is.True);
			simulation.Advance(72);
			long equityAfterFirstRescue = state.Finance.Cash - state.Finance.Debt;
			simulation.Advance(248);

			OrderState secondRescue = state.Orders.Single(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered);
			Assert.That(simulation.Accept(secondRescue.Id), Is.True);
			simulation.Advance(72);
			long equityAfterSecondRescue = state.Finance.Cash - state.Finance.Debt;
			simulation.Advance(248);

			OrderState thirdRescue = state.Orders.Single(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered);
			Assert.That(simulation.Accept(thirdRescue.Id), Is.True);
			simulation.Advance(72);
			long equityAfterThirdRescue = state.Finance.Cash - state.Finance.Debt;

			Assert.That(equityAfterSecondRescue, Is.EqualTo(equityAfterFirstRescue - 100));
			Assert.That(equityAfterThirdRescue, Is.EqualTo(equityAfterSecondRescue - 100));
			Assert.That(state.Employees, Is.Empty);
		}

		[Test]
		public void RescueOfferRequiresLowCashWithoutAnActiveRegularProject()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			FinanceSystem.Initialize(state.Finance, 501);
			CompanySimulation simulation = new(state, SimulationTimeConfig.Load().RescueRules);
			simulation.Advance(1);
			Assert.That(state.Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.False);

			FinanceSystem.Initialize(state.Finance, 500);
			simulation.Advance(1);
			Assert.That(state.Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.True);
			Assert.That(simulation.Accept(1), Is.True);
			FinanceSystem.Initialize(state.Finance, 0);
			simulation.Advance(1);

			Assert.That(state.Orders.Any(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered), Is.False);
		}

		[Test]
		public void DecliningRescueClosesOnlyAfterTheRestructuringWindow()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Employees.Clear();
			FinanceSystem.Initialize(state.Finance, 0);
			CompanySimulation simulation = new(state, SimulationTimeConfig.Load().RescueRules);
			simulation.Advance(1);
			Assert.That(simulation.CanDeclineRescue, Is.False);
			simulation.Advance(8 * CompanySimulation.SecondsPerWeek);

			Assert.That(simulation.CanDeclineRescue, Is.True);
			CommandResult decline = simulation.ExecuteCommand(new DeclineRescueCommand());
			Assert.That(decline.Succeeded, Is.True);
			Assert.That(simulation.IsBankrupt, Is.True);
			long closedAt = state.GameSeconds;
			simulation.Advance(100);
			Assert.That(state.GameSeconds, Is.EqualTo(closedAt));
			Assert.That(simulation.ExecuteCommand(new AcceptOrderCommand(1)).ErrorCode, Is.EqualTo("company.closed"));
		}

		[Test]
		public void SeedReproducesTheOfferBoardAndRushShortensVerification()
		{
			CompanyState regular = CompanySimulation.Create(1000, 42);
			CompanyState urgent = CompanySimulation.Create(1000, 42);
			CompanySimulation first = new(regular);
			CompanySimulation second = new(urgent);
			first.BuyQaStand();
			second.BuyQaStand();
			first.Accept(1);
			second.Accept(1, rush: true);

			Assert.That(
				regular.Orders.Select(order => order.TemplateId),
				Is.EqualTo(urgent.Orders.Select(order => order.TemplateId))
			);
			first.Advance(310);
			second.Advance(310);
			Assert.That(regular.Orders[0].Stage, Is.EqualTo(OrderStage.Verification));
			Assert.That(urgent.Orders[0].Stage, Is.EqualTo(OrderStage.Released));
			Assert.That(urgent.Orders[0].Quality, Is.EqualTo(73));
		}

		[Test]
		public void ContractForecastUsesPriorityRangeOnDeepCopies()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.BuyQaStand(), Is.True);
			state.Orders.Add(new OrderState { Id = 2, TemplateId = 1, Stage = OrderStage.Offered });
			state.Orders.Add(new OrderState { Id = 3, TemplateId = 2, Stage = OrderStage.Offered });
			state.NextOrderId = 4;
			Assert.That(simulation.Accept(1), Is.True);
			Assert.That(simulation.Accept(2), Is.True);
			string before = JsonUtility.ToJson(state);

			CompanyForecast forecast = CompanyForecaster.Estimate(state, 3, reuse: true, horizonSeconds: 30000);

			Assert.That(JsonUtility.ToJson(state), Is.EqualTo(before));
			Assert.That(forecast.HorizonSeconds, Is.EqualTo(30000));
			Assert.That(forecast.Scenarios.Select(item => item.Priority), Is.EqualTo(new[] { 0, 2 }));
			Assert.That(forecast.HasCompleteRange, Is.True);
			Assert.That(forecast.EarliestEtaSeconds, Is.LessThanOrEqualTo(forecast.LatestEtaSeconds));
			Assert.That(forecast.Assumptions, Does.Contain("priorityRange"));
		}

		[Test]
		public void ContractForecastReportsQaBlockerAndHonorsItsHorizon()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);

			CompanyForecast shortForecast = CompanyForecaster.Estimate(state, 1, reuse: true, horizonSeconds: 1);
			CompanyForecast blockedForecast = CompanyForecaster.Estimate(state, 1, reuse: true, horizonSeconds: 1000);

			Assert.That(shortForecast.EarliestEtaSeconds, Is.Null);
			Assert.That(shortForecast.Scenarios.All(item => item.HorizonExceeded), Is.True);
			Assert.That(blockedForecast.Scenarios.All(item => item.Blocker == BlockReason.QaStand), Is.True);
		}
	}
}