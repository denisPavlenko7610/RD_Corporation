using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public enum District { ArtisanYard, NorthMarket, QuietQuay }
	public enum CampaignChapter { Atelier, ProductStudio, DistrictPlatform, Complete }

	public sealed partial class CompanySimulation
	{
		public bool SelectDistrict(District district)
		{
			if (!DistrictUnlocked(district, _state.Chapter))
			{
				return false;
			}

			_state.SelectedDistrict = district;
			RefillBoard();
			return true;
		}

		public static bool DistrictUnlocked(District district, CampaignChapter chapter) =>
			Enum.IsDefined(typeof(District), district) && (int)district <= (int)chapter;

		public static bool OfferVisible(OrderState order, District district) =>
			order.TemplateId == OrderCatalog.RescueId || OrderCatalog.DistrictOf(order.TemplateId) == district
			|| (order.LegacyOffer && district == District.ArtisanYard);

		public static bool IsClient(OrderState order) => order.Stage == OrderStage.Released
			&& !order.Superseded && OrderCatalog.Get(order.TemplateId).Subscription > 0;

		public int ReleasedContracts => _state.Orders.Count(order => order.Stage == OrderStage.Released && order.TemplateId != OrderCatalog.RescueId);
		public bool ReleasedReuse => _state.Orders.Any(order => order.Stage == OrderStage.Released && order.ReusedModules != Capability.None);
		public int ActiveClients => Clients().Count(order => !SubscriptionPaused(order));
		public int PublishedCapabilities => _state.Modules.Select(module => module.Capability).Distinct().Count();

		public bool DeliveredIn(District district) => _state.Orders.Any(order => order.Stage == OrderStage.Released
			&& order.TemplateId != OrderCatalog.RescueId && OrderCatalog.DistrictOf(order.TemplateId) == district);

		private void UpdateCampaign()
		{
			for (;;)
			{
				bool complete = _state.Chapter switch
				{
					CampaignChapter.Atelier => ReleasedContracts >= 2 && ReleasedReuse,
					CampaignChapter.ProductStudio => ActiveClients >= 2 && _state.Expanded && DeliveredIn(District.NorthMarket),
					CampaignChapter.DistrictPlatform => PublishedCapabilities >= 3 && ActiveClients >= 4 && _state.CompletedMigrations > 0
						&& DeliveredIn(District.QuietQuay),
					_ => false
				};
				if (!complete)
				{
					return;
				}

				_state.Chapter++;
			}
		}

		private bool AvailableContract(int id)
		{
			if (OrderCatalog.DistrictOf(id) != _state.SelectedDistrict
				|| _state.Orders.Any(order => order.TemplateId == id && order.Stage != OrderStage.Cancelled))
			{
				return false;
			}

			int prior = OrderCatalog.Prerequisite(id);
			return prior < 0 || _state.Orders.Any(order => order.TemplateId == prior && order.Stage == OrderStage.Released);
		}

		private IEnumerable<int> RecoveryContracts()
		{
			if (_state.SelectedDistrict != District.ArtisanYard ||
				(_state.Reputation >= ExpansionReputation && (_state.Chapter != CampaignChapter.Atelier || ReleasedReuse)))
			{
				yield break;
			}

			foreach (int id in OrderCatalog.Contracts)
			{
				if (OrderCatalog.DistrictOf(id) == District.ArtisanYard
					&& _state.Orders.Any(order => order.TemplateId == id && order.Stage == OrderStage.Released)
					&& !_state.Orders.Any(order => order.TemplateId == id && (order.Active || order.Stage == OrderStage.Offered)))
				{
					yield return id;
				}
			}
		}

		private bool ClientAlreadyWorking(OrderState candidate)
		{
			string client = OrderCatalog.Get(candidate.TemplateId).ClientKey;
			return _state.Orders.Any(order => order.Active && OrderCatalog.Get(order.TemplateId).ClientKey == client);
		}

		private void ReplaceSubscription(OrderState released)
		{
			if (!IsClient(released))
			{
				return;
			}

			string client = OrderCatalog.Get(released.TemplateId).ClientKey;
			foreach (OrderState previous in Clients().Where(order => order != released
				&& OrderCatalog.Get(order.TemplateId).ClientKey == client))
			{
				released.SupportBacklog = Math.Max(released.SupportBacklog, previous.SupportBacklog);
				previous.SupportBacklog = 0;
				previous.Superseded = true;
				foreach (OfficeOperation job in _state.Operations.Where(item => item.ClientId == previous.Id).ToArray())
				{
					ModulePin pin = released.Pins.Find(item => item.Capability == job.Capability);
					if (pin != null && pin.Version < job.Version)
					{
						job.ClientId = released.Id;
					}
					else
					{
						_state.Operations.Remove(job);
					}
				}
			}
		}

		private void UpgradeCampaign()
		{
			foreach (OrderState order in _state.Orders.Where(order => order.Stage == OrderStage.Offered &&
				OrderCatalog.DistrictOf(order.TemplateId) != District.ArtisanYard))
				order.LegacyOffer = true;

			// Only settled periods present in the ledger can be carried forward.
			long period = _state.GameSeconds / SettlementPeriodSeconds * SettlementPeriodSeconds;
			foreach (long at in new[] { period, period - SettlementPeriodSeconds })
			{
				List<FinanceTransaction> entries = _state.Finance.Transactions.Where(item => item.At == at).ToList();
				if (!entries.Any(item => item.Reason == CashReason.Payroll) || !entries.Any(item => item.Reason == CashReason.Rent))
				{
					break;
				}

				long net = entries.Where(item => item.Reason is CashReason.Subscription or CashReason.Payroll or CashReason.Rent).Sum(item => item.Amount);
				if (at == period)
				{
					_state.LastOperatingProfit = (int)Math.Clamp(net, int.MinValue, int.MaxValue);
				}
				if (net <= 0)
				{
					break;
				}

				_state.PositivePeriods++;
			}

			int pilots = _state.Finance.Transactions.Count(item => item.Reason == CashReason.EventReward && item.Amount == 240);
			int confirmedPins = _state.Orders.Where(IsClient).Count(order => order.Pins.Any(pin => pin.Version > 1 &&
				(order.ReusedModules & pin.Capability) == 0));
			_state.CompletedMigrations = Math.Max(pilots, confirmedPins);
			UpdateCampaign();
			if (_state.Chapter != CampaignChapter.Atelier)
			{
				RefillBoard();
			}
		}
	}
}
