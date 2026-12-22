using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	internal sealed partial class OfficePanels
	{
		public void OpenCity() => SelectTab("city");
		public void OpenTutorialTab(string tab) => SelectTab(tab);

		private static string CampaignKey(CompanyQuerySnapshot state) =>
			$"{state.Chapter}:{state.SelectedDistrict}:{state.Expanded}:{state.PositivePeriods}:{state.LastOperatingProfit}:"
			+ $"{state.CompletedMigrations}:{state.ReleasedContracts}:{state.ReleasedReuse}:{state.ActiveClients}:{state.PublishedCapabilities}";

		private void DrawCity(VisualElement panel)
		{
			VisualElement chapter = Card(panel, _text.Get("chapter-" + _state.Chapter), "campaign-goals", accent: "card-accent");
			List<(bool Done, string Text)> goals = new();
			switch (_state.Chapter)
			{
				case CampaignChapter.Atelier:
					goals.Add((_state.ReleasedContracts >= 2, _text.Get("goalReleases", Math.Min(_state.ReleasedContracts, 2), 2)));
					goals.Add((_state.ReleasedReuse, _text.Get("goalReuse")));
					break;
				case CampaignChapter.ProductStudio:
					goals.Add((_state.ActiveClients >= 2, _text.Get("goalClients", Math.Min(_state.ActiveClients, 2), 2)));
					goals.Add((_state.Expanded, _text.Get("goalAnnex")));
					goals.Add((_state.PositivePeriods >= 2, _text.Get("goalProfit", _state.PositivePeriods, _state.LastOperatingProfit)));
					goals.Add((_state.DeliveredIn(District.NorthMarket), _text.Get("goalMarket")));
					break;
				case CampaignChapter.DistrictPlatform:
					goals.Add((_state.PublishedCapabilities >= 3, _text.Get("goalModules", Math.Min(_state.PublishedCapabilities, 3))));
					goals.Add((_state.ActiveClients >= 4, _text.Get("goalClients", Math.Min(_state.ActiveClients, 4), 4)));
					goals.Add((_state.CompletedMigrations > 0, _text.Get("goalMigration")));
					goals.Add((_state.DeliveredIn(District.QuietQuay), _text.Get("goalQuay")));
					break;
				default:
					chapter.Add(OfficeUi.Callout(_text.Get("campaignComplete"), "check", "good"));
					break;
			}

			foreach ((bool done, string text) in goals)
				chapter.Add(Goal(done, text));

			if (goals.Count > 0)
			{
				chapter.Add(OfficeUi.Meter(goals.Count(goal => goal.Done) / (float)goals.Count, "good", tall: true));
			}

			panel.Add(Detail(_text.Get("districtHeading"), "section"));
			foreach (District district in Enum.GetValues(typeof(District)))
			{
				bool allowed = _state.DistrictUnlocked(district);
				VisualElement card = Card(
					panel,
					_text.Get("district-" + district),
					"market-" + district,
					lead: OfficeUi.IconAvatar("pin", true),
					accent: "card-accent"
				);
				card.AddToClassList("district-card");
				card.AddToClassList("district-" + district);
				card.EnableInClassList("district-locked", !allowed);
				card.Add(Detail(_text.Get("marketDescription-" + district)));
				if (!allowed)
				{
					VisualElement chips = OfficeUi.Row("chips");
					chips.Add(OfficeUi.Chip(_text.Get("lockedDistrict", _text.Get("chapter-" + (CampaignChapter)(int)district)), "lock", "warn"));
					card.Add(chips);
				}
				else
				{
					bool selected = district == _state.SelectedDistrict;
					Button browse = Action("district-" + district, _text.Get(selected ? "selectedDistrict" : "openDistrict"), () =>
					{
						if (!selected)
						{
							_commit(new SelectDistrictCommand(district));
						}

						SelectTab("orders");
					}, true);
					VisualElement actions = Actions(card);
					actions.Add(browse);
				}
			}
		}

		private static VisualElement Goal(bool achieved, string text)
		{
			VisualElement row = OfficeUi.Row("goal-row");
			row.EnableInClassList("goal-done", achieved);
			row.Add(OfficeUi.Icon(achieved ? "check-circle" : "circle", "goal-icon"));
			row.Add(OfficeUi.Text(text, "goal-text"));
			return row;
		}
	}
}
