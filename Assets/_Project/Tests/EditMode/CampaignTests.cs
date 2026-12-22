using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class CampaignTests
	{
		[Test]
		public void CatalogContainsTheCompleteMvpContent()
		{
			Assert.That(OrderCatalog.Contracts.Count, Is.EqualTo(18));
			Assert.That(OrderCatalog.Contracts.Select(id => OrderCatalog.Get(id).ClientKey).Distinct().Count(), Is.EqualTo(12));
			foreach (District district in Enum.GetValues(typeof(District)))
				Assert.That(OrderCatalog.Contracts.Count(id => OrderCatalog.DistrictOf(id) == district), Is.EqualTo(6));

			int capabilities = OrderCatalog.Contracts.Aggregate(0, (mask, id) => mask | (int)OrderCatalog.Requirements(id));
			Assert.That(capabilities, Is.EqualTo(511));
			Assert.That(Enum.GetValues(typeof(FurnitureKind)).Length, Is.EqualTo(16));
			Assert.That(Enum.GetValues(typeof(OfficeEventKind)).Length, Is.EqualTo(10));
		}

		[Test]
		public void ACompanyCanCompleteAllThreeChaptersThroughNormalCommands()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			SetTestFunds(state, 100000);
			CompanySimulation sim = new(state);
			Assert.That(sim.SelectDistrict(District.NorthMarket), Is.False);
			Assert.That(sim.Build(FurnitureKind.AutomationRack, 6, 4, 0), Is.False);
			Assert.That(sim.BuyQaStand(), Is.True);
			Assert.That(sim.Build(FurnitureKind.Desk, 5, 4, 0), Is.True);
			Assert.That(sim.Hire(3), Is.True);

			Assert.That(sim.Accept(1), Is.True);
			sim.Advance(340);
			OrderState clinic = state.Orders.Single(order => order.TemplateId == 1);
			Assert.That(sim.Accept(clinic.Id), Is.True);
			Assert.That(clinic.ReusedModules, Is.EqualTo(Capability.Slots));
			sim.Advance(750);
			Assert.That(state.Chapter, Is.EqualTo(CampaignChapter.ProductStudio));
			Assert.That(sim.SelectDistrict(District.QuietQuay), Is.False);
			Assert.That(sim.Expand(), Is.True);
			Assert.That(sim.SelectDistrict(District.NorthMarket), Is.True);
			BuildAtFirstValidPlacement(sim, state, FurnitureKind.Desk);
			Assert.That(sim.Build(FurnitureKind.SupportDesk, 6, 2, 0), Is.True);
			Assert.That(sim.SetSupportDuty(3, true), Is.True);

			OrderState market = Offer(state, District.NorthMarket);
			Assert.That(sim.Accept(market.Id), Is.True);
			sim.Advance(1800);
			Assert.That(market.Stage, Is.EqualTo(OrderStage.Released));
			Assert.That(sim.Hire(7), Is.True);
			Assert.That(sim.SetSupportDuty(1, true), Is.True);
			BuildAtFirstValidPlacement(sim, state, FurnitureKind.SupportDesk);
			BuildAtFirstValidPlacement(sim, state, FurnitureKind.SupportDesk);
			int subscriptionTransactions = state.Finance.Transactions.Count(item => item.Reason == CashReason.Subscription);
			sim.Advance(CompanySimulation.PeriodSeconds * 8L);
			Assert.That(state.Finance.Transactions.Count(item => item.Reason == CashReason.Subscription), Is.GreaterThan(subscriptionTransactions));
			string clientBacklogs = string.Join(", ", state.Orders.Where(CompanySimulation.IsClient)
				.Select(order => $"{order.Id}:{order.SupportBacklog}/{sim.SupportDemand(order)}"));
			Assert.That(sim.ActiveClients, Is.GreaterThanOrEqualTo(2), clientBacklogs);
			Assert.That(sim.SetSupportDuty(1, false), Is.True);
			Assert.That(state.PositivePeriods, Is.Zero);
			Assert.That(state.LastOperatingProfit, Is.LessThan(0));
			Assert.That(state.Chapter, Is.EqualTo(CampaignChapter.DistrictPlatform));

			Assert.That(sim.Stabilize(Capability.Slots), Is.True);
			sim.Advance(260);
			Assert.That(sim.MigrateClient(1, Capability.Slots), Is.True);
			sim.Advance(100);
			Assert.That(state.CompletedMigrations, Is.EqualTo(1));
			Assert.That(state.Chapter, Is.EqualTo(CampaignChapter.DistrictPlatform));
			Assert.That(sim.SelectDistrict(District.QuietQuay), Is.True);
			OrderState quay = Offer(state, District.QuietQuay);
			Assert.That(sim.Accept(quay.Id), Is.True);
			sim.Advance(1100);
			Assert.That(quay.Stage, Is.EqualTo(OrderStage.Released));
			Assert.That(state.Chapter, Is.EqualTo(CampaignChapter.Complete));
			Assert.That(sim.ActiveClients, Is.GreaterThanOrEqualTo(4));
		}

		[Test]
		public void FollowUpChangesOnlyOneSubscriptionAndCarriesTheOutstandingSupport()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation sim = new(state);
			sim.BuyQaStand();
			sim.Accept(1);
			sim.Advance(338);
			OrderState initial = state.Orders[0];
			OrderState clinic = state.Orders.Single(order => order.TemplateId == 1);
			sim.Accept(clinic.Id);
			initial.SupportBacklog = 2 * CompanySimulation.SupportUnit;
			OrderState followUp = state.Orders.Single(order => order.TemplateId == 6);
			Assert.That(sim.Accept(followUp.Id), Is.True);
			sim.Advance(1100);

			Assert.That(followUp.Stage, Is.EqualTo(OrderStage.Released));
			Assert.That(initial.Superseded, Is.True);
			Assert.That(initial.SupportBacklog, Is.Zero);
			Assert.That(followUp.SupportBacklog, Is.GreaterThan(2 * CompanySimulation.SupportUnit));
			sim.Advance(600);
			Assert.That(state.Finance.Transactions.Any(item => item.ProjectId == initial.Id && item.Reason == CashReason.Subscription &&
				item.At > state.GameSeconds - 600), Is.False);
		}

		[Test]
		public void CampaignAndDistrictBoardStayDeterministicAcrossOfflineAdvancement()
		{
			CompanyState state = CompanySimulation.Create(1000, 73);
			RescueRules rescueRules = SimulationTimeConfig.Load().RescueRules;
			CompanySimulation sim = new(state, rescueRules);
			sim.BuyQaStand();
			sim.Accept(1);
			sim.AdvanceTo(1340, offline: false);
			sim.Accept(state.Orders.Single(order => order.TemplateId == 1).Id);
			CompanyState offline = JsonUtility.FromJson<CompanyState>(JsonUtility.ToJson(state));
			for (int time = 1349; time < 2140; time += 9)
				sim.AdvanceTo(time, offline: false);

			sim.AdvanceTo(2140, offline: false);
			new CompanySimulation(offline, rescueRules).AdvanceTo(2140, offline: true);
			Assert.That(state.Chapter, Is.EqualTo(CampaignChapter.ProductStudio));
			Assert.That(JsonUtility.ToJson(offline), Is.EqualTo(JsonUtility.ToJson(state)));
			Assert.That(sim.SelectDistrict(District.NorthMarket), Is.True);
			int[] original = state.Orders.Where(order => order.Stage == OrderStage.Offered && order.TemplateId != OrderCatalog.RescueId &&
				CompanySimulation.OfferVisible(order, District.NorthMarket))
				.Select(order => order.Id).ToArray();
			Assert.That(original, Has.Length.EqualTo(3));
			Assert.That(state.Orders.Any(order => order.Stage == OrderStage.Offered && order.TemplateId == OrderCatalog.RescueId), Is.True);
			sim.SelectDistrict(District.ArtisanYard);
			sim.SelectDistrict(District.NorthMarket);
			Assert.That(state.Orders.Where(order => order.Stage == OrderStage.Offered && order.TemplateId != OrderCatalog.RescueId &&
				CompanySimulation.OfferVisible(order, District.NorthMarket))
				.Select(order => order.Id), Is.EqualTo(original));
		}

		[Test]
		public void TheNextChapterUnlocksResearchAndSupportSpecialists()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			SetTestFunds(state, 100000);
			CompanySimulation sim = new(state);
			Assert.That(sim.Build(FurnitureKind.Desk, 5, 4, 0), Is.True);
			Assert.That(sim.Build(FurnitureKind.Desk, 6, 4, 0), Is.True);
			Assert.That(sim.Hire(7), Is.False);
			sim.BuyQaStand();
			sim.Accept(1);
			sim.Advance(338);
			sim.Accept(state.Orders.Single(order => order.TemplateId == 1).Id);
			sim.Advance(800);

			Assert.That(sim.Hire(6), Is.True);
			Assert.That(sim.Hire(7), Is.True);
			EmployeeState analyst = state.Employees.Single(worker => worker.DefinitionId == 6);
			EmployeeState support = state.Employees.Single(worker => worker.DefinitionId == 7);
			Assert.That(support.SupportDuty, Is.True);
			Assert.That(sim.Build(FurnitureKind.SupportDesk, 8, 2, 0), Is.True);
			Assert.That(sim.SelectDistrict(District.NorthMarket), Is.True);
			OrderState market = Offer(state, District.NorthMarket);
			Assert.That(sim.Accept(market.Id), Is.True);
			Assert.That(sim.Assign(support.Id, market.Id), Is.False);
			AdvanceReport report = sim.Advance(0);
			Assert.That(report.Workers.Any(work => work.EmployeeId == analyst.Id && work.OrderId == market.Id && work.Stage == OrderStage.Research), Is.True);
			Assert.That(report.Workers.Any(work => work.EmployeeId == support.Id && work.Stage == OrderStage.Support), Is.True);
		}

		[Test]
		public void TheSupportRetainerAddsWorkAndPaysOnlyOnce()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			SetTestFunds(state, 100000);
			CompanySimulation sim = new(state);
			sim.BuyQaStand();
			sim.Accept(1);
			sim.Advance(338);
			Assert.That(sim.ResolveEvent(false), Is.True);
			while (state.GameSeconds < 1800 && state.Notice?.Kind != OfficeEventKind.SupportRetainer)
				sim.Advance(1);

			Assert.That(state.Notice.Kind, Is.EqualTo(OfficeEventKind.SupportRetainer));
			int backlog = state.Orders[0].SupportBacklog;
			long cash = state.Finance.Cash;
			Assert.That(sim.ResolveEvent(true), Is.True);
			Assert.That(state.Orders[0].SupportBacklog, Is.EqualTo(backlog + 2 * CompanySimulation.SupportUnit));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash + 180));
			Assert.That(sim.ResolveEvent(true), Is.False);
		}

		private static OrderState Offer(CompanyState state, District district) => state.Orders.First(order =>
			order.Stage == OrderStage.Offered && order.TemplateId != OrderCatalog.RescueId && OrderCatalog.DistrictOf(order.TemplateId) == district);

		private static void BuildAtFirstValidPlacement(CompanySimulation simulation, CompanyState state, FurnitureKind kind)
		{
			for (int x = 0; x < OfficeGrid.Columns(state.Expanded); x++)
			{
				for (int z = 0; z < OfficeGrid.Depth; z++)
				{
					for (int rotation = 0; rotation < 4; rotation++)
					{
						if (simulation.PreviewPlacement(kind, x, z, rotation) != PlacementIssue.Valid)
						{
							continue;
						}

						Assert.That(simulation.Build(kind, x, z, rotation), Is.True);
						return;
					}
				}
			}

			Assert.Fail($"No valid placement was available for {kind}.");
		}

		private static void SetTestFunds(CompanyState state, long cash)
		{
			state.Finance.OpeningCash = cash;
			state.Finance.Cash = cash;
		}
	}
}
