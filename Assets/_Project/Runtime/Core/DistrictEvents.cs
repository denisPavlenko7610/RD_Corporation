using System;
using System.Linq;

namespace RD.Corporation
{
	public sealed partial class CompanySimulation
	{
		private void RefreshDistrictEvents()
		{
			OrderState client = Clients().FirstOrDefault();
			if (client == null)
			{
				return;
			}

			if (_state.Expanded && OfferEvent(OfficeEventKind.AnnexWelcome, client.Id))
			{
				return;
			}

			OrderState paused = Clients().FirstOrDefault(SubscriptionPaused);
			if (paused != null && OfferEvent(OfficeEventKind.SupportRetainer, paused.Id))
			{
				return;
			}

			OrderState market = _state.Orders.Where(order => order.Active && OrderCatalog.DistrictOf(order.TemplateId) == District.NorthMarket
				&& order.DueAt - _state.GameSeconds >= 60 && order.DeadlineBonus == 0)
				.OrderBy(order => order.DueAt).ThenBy(order => order.Id).FirstOrDefault();
			if (market != null && OfferEvent(OfficeEventKind.MarketDeadline, market.Id))
			{
				_state.Notice.ExpiresAt = Math.Min(market.DueAt, _state.Notice.ExpiresAt);
				return;
			}

			if (_state.Chapter >= CampaignChapter.ProductStudio && PublishedCapabilities >= 3
				&& FinanceSystem.CanSpend(_state.Finance, 120) && OfferEvent(OfficeEventKind.LibraryReview, client.Id))
			{
				return;
			}

			ModuleState grant = _state.Modules.OrderBy(module => module.Capability).FirstOrDefault(module => module.Version > 1);
			if (_state.Chapter >= CampaignChapter.ProductStudio && grant != null && OfferEvent(OfficeEventKind.VersionGrant, client.Id, grant.Capability))
			{
				return;
			}

			OrderState quay = Clients().FirstOrDefault(order => OrderCatalog.DistrictOf(order.TemplateId) == District.QuietQuay
				&& order.SupportBacklog >= 4 * SupportUnit);
			if (FinanceSystem.CanSpend(_state.Finance, 100) && quay != null &&
				OfferEvent(OfficeEventKind.QuayAudit, quay.Id))
			{
				return;
			}

			if (_state.Chapter == CampaignChapter.Complete)
			{
				OfferEvent(OfficeEventKind.DistrictFestival, client.Id);
			}
		}

		private bool OfferEvent(OfficeEventKind kind, int orderId, Capability capability = Capability.None)
		{
			if ((_state.EventHistory & (int)kind) != 0)
			{
				return false;
			}

			OpenNotice(kind, orderId, capability);
			return true;
		}

		private bool ResolveDistrictEvent(OfficeEvent notice)
		{
			OrderState client = Find(notice.OrderId);
			switch (notice.Kind)
			{
				case OfficeEventKind.AnnexWelcome:
					Receive(150, CashReason.EventReward, notice.OrderId);
					return true;
				case OfficeEventKind.SupportRetainer:
					if (client == null || !IsClient(client))
					{
						return false;
					}

					Receive(180, CashReason.EventReward, client.Id);
					client.SupportBacklog = Math.Min(client.SupportBacklog + 2 * SupportUnit, 6 * SupportDemand(client) * SupportUnit);
					return true;
				case OfficeEventKind.MarketDeadline:
					if (client == null || !client.Active || client.DueAt <= _state.GameSeconds || client.DeadlineBonus != 0)
					{
						return false;
					}

					client.DeadlineBonus = 260;
					return true;
				case OfficeEventKind.LibraryReview:
					if (!FinanceSystem.CanSpend(_state.Finance, 120))
					{
						return false;
					}

					Spend(120, CashReason.Community);
					_state.Reputation += 2;
					return true;
				case OfficeEventKind.VersionGrant:
					Receive(200, CashReason.EventReward, notice.OrderId);
					return true;
				case OfficeEventKind.QuayAudit:
					if (client == null || !IsClient(client) || client.SupportBacklog <= 0 ||
						!FinanceSystem.CanSpend(_state.Finance, 100))
					{
						return false;
					}

					Spend(100, CashReason.Community);
					client.SupportBacklog = Math.Max(0, client.SupportBacklog - 4 * SupportUnit);
					_state.Reputation++;
					return true;
				case OfficeEventKind.DistrictFestival:
					Receive(300, CashReason.EventReward, notice.OrderId);
					_state.Reputation++;
					return true;
				default:
					return false;
			}
		}
	}
}
