using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class CompanySimulationTests
	{
		[Test]
		public void FirstOrderWaitsForQaThenPaysExactlyOnce()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Accept(1), Is.True);
			Assert.That(simulation.Accept(1), Is.False);
			Assert.That(state.Cash, Is.EqualTo(2900));

			AdvanceReport blocked = simulation.Advance(225);
			Assert.That(state.Orders[0].Stage, Is.EqualTo(OrderStage.Verification));
			Assert.That(blocked.Blocked.Single().Reason, Is.EqualTo(BlockReason.QaStand));
			Assert.That(simulation.BuyQaStand(), Is.True);
			Assert.That(simulation.BuyQaStand(), Is.False);

			Assert.That(simulation.Advance(112).Released, Is.Empty);
			Assert.That(simulation.Advance(1).Released, Is.EqualTo(new[] { 1 }));
			Assert.That(simulation.Advance(1).Released, Is.Empty);
			Assert.That(state.Cash, Is.EqualTo(3650));
			Assert.That(state.Reputation, Is.EqualTo(3));
			Assert.That(state.Ledger.Count(entry => entry.Reason == CashReason.Release), Is.EqualTo(1));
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
			CompanySimulation simulation = new(state);
			simulation.Accept(1);
			simulation.Advance(qaAt);
			simulation.BuyQaStand();
			simulation.Advance(113);

			Assert.That(state.Ledger.Single(entry => entry.Reason == CashReason.Release).Amount, Is.EqualTo(payout));
			Assert.That(state.Reputation, Is.EqualTo(reputation));
		}

		[Test]
		public void ReleaseAndSubscriptionPrecedePayrollAtThePeriodBoundary()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.Accept(1);
			simulation.Advance(487);
			simulation.BuyQaStand();
			simulation.Advance(112);

			Assert.That(state.GameSeconds, Is.EqualTo(599));
			Assert.That(state.Orders[0].Stage, Is.EqualTo(OrderStage.Verification));
			Assert.That(state.Ledger.Any(entry => entry.At == 600), Is.False);

			simulation.Advance(1);

			Assert.That(
				state.Ledger.Where(entry => entry.At == 600).Select(entry => entry.Reason),
				Is.EqualTo(new[] { CashReason.Release, CashReason.Subscription, CashReason.Payroll, CashReason.Rent })
			);
			Assert.That(state.Notice.Kind, Is.EqualTo(OfficeEventKind.FirstRelease));
			Assert.That(state.Cash, Is.EqualTo(3540));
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
			Assert.That(state.Debt, Is.EqualTo(48 * 170 - 2500));
			Assert.That(simulation.AdvanceTo(41000, offline: true).Seconds, Is.Zero);
			Assert.That(simulation.AdvanceTo(40900, offline: true).ClockRolledBack, Is.True);
			Assert.That(state.UtcSeconds, Is.EqualTo(41000));
			Assert.That(simulation.AdvanceTo(41001, offline: false).Seconds, Is.EqualTo(1));
		}

		[Test]
		public void EmptyTreasuryCanCancelBlockedWorkAndRecoverWithoutQa()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			simulation.Accept(1);
			simulation.Advance(20 * 600);
			Assert.That(state.Cash, Is.Zero);
			Assert.That(simulation.BuyQaStand(), Is.False);
			long debt = state.Debt;
			Assert.That(simulation.Cancel(1), Is.True);
			Assert.That(state.Debt, Is.EqualTo(debt + 400));

			OrderState rescue = state.Orders.Single(order => OrderCatalog.Get(order.TemplateId).ClientKey == "rescue");
			Assert.That(simulation.Accept(rescue.Id), Is.True);
			simulation.Advance(72);
			Assert.That(state.Cash, Is.EqualTo(488));
			Assert.That(state.Debt, Is.EqualTo(debt + 238));
			Assert.That(simulation.BuyQaStand(), Is.True);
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