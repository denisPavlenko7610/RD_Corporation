using System;
using System.Collections.Generic;
using System.Linq;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	// Builds the order cards. Offers and releases are static; active orders update their progress every tick.
	internal sealed class OfficeOrderBoard
	{
		private static readonly string[] ChipTones = { "info", "good", "warn", "bad" };
		private readonly VisualElement _root;
		private readonly ILocalizationService _text;
		private readonly Action<CompanyCommand> _execute;
		private readonly Func<int, bool, CompanyForecast> _forecast;
		private readonly Action _refresh;
		private readonly Action<string> _openTab;
		private readonly Dictionary<int, ActiveCard> _active = new();
		private string _layout;
		private int _pendingCancellation;

		public OfficeOrderBoard(
			VisualElement root,
			ILocalizationService text,
			Action<CompanyCommand> execute,
			Func<int, bool, CompanyForecast> forecast,
			Action refresh,
			Action<string> openTab
		)
		{
			_root = root;
			_text = text;
			_execute = execute;
			_forecast = forecast;
			_refresh = refresh;
			_openTab = openTab;
		}

		public void Invalidate() => _layout = null;
		public void ResetCancellation() => _pendingCancellation = 0;

		public void Render(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			CompanyOrderSnapshot[] orders = state.Orders.Where(order => order.Stage != OrderStage.Cancelled &&
				(order.Stage != OrderStage.Offered || order.OfferVisible))
				.OrderBy(order => order.Active ? 0 : order.Stage == OrderStage.Offered ? 1 : 2)
				.ThenByDescending(order => order.Priority).ThenBy(order => order.Id).ToArray();
			string layout = string.Join(",", orders.Select(order => $"{order.Id}:{order.Stage}:{order.Priority}")) +
				$"/{_pendingCancellation}/" +
				string.Join(",", state.Modules.Select(item => $"{item.Capability}:{item.Version}:{item.Debt}")) +
				"/" +
				string.Join(
					",",
					state.Employees.Select(item => $"{item.Id}:{item.OrderId}:{item.Skill}:{item.TrainingEndsAt}:{item.SupportDuty}")
				) +
				"/" +
				string.Join(",", state.Furniture.Select(item => $"{item.Id}:{item.X}:{item.Z}:{item.Rotation}"));
			if (_layout != layout)
			{
				_layout = layout;
				_active.Clear();
				VisualElement list = _root.Q("orders");
				list.Clear();
				string[] headings = { "sectionActive", "sectionOffers", "sectionDone" };
				for (int group = 0; group < headings.Length; group++)
				{
					CompanyOrderSnapshot[] members = orders.Where(order => GroupOf(order) == group).ToArray();
					if (members.Length == 0 && group != 1)
						continue;

					list.Add(OfficeUi.Text(_text.Get(headings[group]), "section"));
					if (members.Length == 0)
						list.Add(OfficeUi.EmptyState(_text.Get("emptyDistrict"), "city"));

					foreach (CompanyOrderSnapshot order in members)
					{
						list.Add(CreateCard(state, order, order.Recipe, order.RushRecipe));
					}
				}
			}

			foreach (CompanyOrderSnapshot order in orders)
			{
				if (_active.TryGetValue(order.Id, out ActiveCard card))
					UpdateActive(card, order, report, state.GameSeconds);
			}
		}

		private static int GroupOf(CompanyOrderSnapshot order) => order.Active ? 0 : order.Stage == OrderStage.Offered ? 1 : 2;

		private VisualElement CreateCard(CompanyQuerySnapshot state, CompanyOrderSnapshot order, RecipePreview normal, RecipePreview rushed)
		{
			int id = order.Id;
			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			bool rescue = order.TemplateId == OrderCatalog.RescueId;
			string client = _text.Get(definition.ClientKey);
			VisualElement card = new() { name = $"order-{id}" };
			card.AddToClassList("card");

			VisualElement head = OfficeUi.Row("card-head");
			head.Add(OfficeUi.Avatar(OfficeUi.Initials(client), OfficeUi.ColorOf(definition.ClientKey), rescue));
			VisualElement titles = new();
			titles.AddToClassList("card-titles");
			titles.Add(OfficeUi.Text(_text.Get(rescue ? definition.ClientKey : "contract-" + order.TemplateId), "card-title"));
			if (definition.Subscription > 0)
			{
				titles.Add(
					OfficeUi.Text(
						_text.Get("orderSource", client, _text.Get("district-" + OrderCatalog.DistrictOf(order.TemplateId))),
						"card-sub"
					)
				);
			}

			head.Add(titles);
			card.Add(head);

			if (order.Stage == OrderStage.Offered)
			{
				card.AddToClassList("card-accent");
				card.AddToClassList("district-" + OrderCatalog.DistrictOf(order.TemplateId));
				head.Add(PriceBadge(order.Price));
				card.Add(OfferDetails(state, order, definition, normal));
				card.Add(OfferActions(order, definition, normal, rushed));
			}
			else if (order.Active)
			{
				card.AddToClassList(order.Stage == OrderStage.Rework ? "card-accent-coral" : "card-accent-blue");
				card.Add(ActiveDetails(order, definition, head, out ActiveCard active));
				_active[id] = active;
				card.Add(ActiveActions(order, definition));
			}
			else
			{
				card.AddToClassList("card-done");
				card.AddToClassList("card-accent-green");
				VisualElement chips = OfficeUi.Row("chips");
				chips.Add(OfficeUi.Chip(_text.Get("done", order.Quality), "check", "good"));
				card.Add(chips);
				card.Add(OfficeUi.Meter(order.Quality / 100f, "good"));
			}

			return card;
		}

		private VisualElement PriceBadge(int price)
		{
			VisualElement badge = new() { pickingMode = PickingMode.Ignore };
			badge.AddToClassList("price-badge");
			badge.Add(OfficeUi.Icon("coin", "chip-icon"));
			badge.Add(OfficeUi.Text(_text.Get("priceChip", price), "price-text"));
			return badge;
		}

		private VisualElement OfferDetails(CompanyQuerySnapshot state, CompanyOrderSnapshot order, OrderDefinition definition, RecipePreview recipe)
		{
			VisualElement details = new();
			VisualElement chips = OfficeUi.Row("chips");
			chips.Add(OfficeUi.Chip(_text.Get("minutesChip", definition.DueSeconds / 60), "clock"));
			chips.Add(OfficeUi.Chip(_text.Get("qualityChip", definition.QualityThreshold), "flask"));
			if (definition.Reputation > 0)
				chips.Add(OfficeUi.Chip(_text.Get("reputationChip", definition.Reputation), "star", "warn"));

			if (definition.Subscription > 0)
				chips.Add(OfficeUi.Chip(_text.Get("subscriptionChip", definition.Subscription), "trend", "good"));

			details.Add(chips);
			if (recipe.Required != Capability.None)
			{
				VisualElement features = OfficeUi.Row("chips");
				features.Add(OfficeUi.Text(_text.Get("featuresLabel"), "chips-label"));
				foreach (Capability capability in Split(recipe.Required))
				{
					bool reused = (recipe.Reused & capability) != 0;
					features.Add(OfficeUi.Chip(_text.Get(capability.ToString()), reused ? "recycle" : null, reused ? "good" : "violet"));
				}

				details.Add(features);
			}

			if (recipe.Reused != Capability.None)
			{
				details.Add(
					OfficeUi.Callout(
						_text.Get("recipeReuse", CapabilitiesText(recipe.Reused), recipe.SavedWork / 6000d, recipe.ExpectedQuality),
						"recycle",
						"good"
					)
				);
			}

			CompanyForecast forecast = _forecast(order.Id, true);
			if (forecast.HasCompleteRange)
			{
				long earliest = forecast.EarliestEtaSeconds.Value;
				long latest = forecast.LatestEtaSeconds.Value;
				details.Add(OfficeUi.Callout(
					_text.Get("forecastRange", earliest / 60, earliest % 60, latest / 60, latest % 60),
					"clock",
					"info"
				));
			}
			else if (forecast.EarliestEtaSeconds.HasValue)
			{
				long earliest = forecast.EarliestEtaSeconds.Value;
				details.Add(OfficeUi.Callout(
					_text.Get("forecastPartial", earliest / 60, earliest % 60, forecast.HorizonSeconds / 60),
					"clock",
					"warn"
				));
				CompanyForecastScenario unresolved = forecast.Scenarios.First(item => !item.EtaSeconds.HasValue);
				details.Add(OfficeUi.Callout(
					_text.Get("forecastBlocked", ForecastBlockText(unresolved, forecast.HorizonSeconds)),
					"warning",
					"warn"
				));
			}
			else
			{
				CompanyForecastScenario unresolved = forecast.Scenarios[0];
				details.Add(OfficeUi.Callout(
					_text.Get("forecastBlocked", ForecastBlockText(unresolved, forecast.HorizonSeconds)),
					"warning",
					"warn"
				));
			}

			string assumptions = string.Join(" ", forecast.Assumptions.Select(item => _text.Get("forecastAssumption-" + item)));
			details.Add(OfficeUi.Callout(
				_text.Get("forecastAssumptions", forecast.HorizonSeconds / 60, assumptions),
				"info",
				"info"
			));
			return details;
		}

		private VisualElement OfferActions(CompanyOrderSnapshot order, OrderDefinition definition, RecipePreview normal, RecipePreview rushed)
		{
			int id = order.Id;
			VisualElement actions = OfficeUi.Row("actions");
			actions.Add(
				ActionButton(
					"accept",
					_text.Get(normal.Reused == Capability.None ? "accept" : "acceptReuse"),
					() => _execute(new AcceptOrderCommand(id)),
					true
				)
			);
			if (normal.Reused != Capability.None)
				actions.Add(ActionButton("fresh", _text.Get("fresh"), () => _execute(new AcceptOrderCommand(id, rush: false, reuse: false))));

			if (definition.Subscription > 0 && rushed.ExpectedQuality >= definition.QualityThreshold)
				actions.Add(ActionButton("rush", _text.Get("rush"), () => _execute(new AcceptOrderCommand(id, rush: true))));

			return actions;
		}

		private VisualElement ActiveDetails(CompanyOrderSnapshot order, OrderDefinition definition, VisualElement head, out ActiveCard card)
		{
			card = new ActiveCard();
			card.StageChip = OfficeUi.Chip(string.Empty, null, "info");
			card.Stage = card.StageChip.Q<Label>();
			card.StageChip.style.flexShrink = 0;
			head.Add(card.StageChip);

			VisualElement details = new();
			VisualElement steps = OfficeUi.Row("steps");
			string[] names = { _text.Get("Research"), _text.Get("Development"), _text.Get("Verification"), _text.Get("stageRelease") };
			card.Steps = new VisualElement[names.Length];
			for (int index = 0; index < names.Length; index++)
			{
				VisualElement step = new() { pickingMode = PickingMode.Ignore };
				step.AddToClassList("step");
				VisualElement bar = new() { pickingMode = PickingMode.Ignore };
				bar.AddToClassList("step-bar");
				step.Add(bar);
				step.Add(OfficeUi.Text(names[index], "step-label"));
				steps.Add(step);
				card.Steps[index] = step;
			}

			details.Add(steps);
			card.Meter = OfficeUi.Meter(0f);
			details.Add(card.Meter);

			VisualElement line = OfficeUi.Row("split-row");
			card.Progress = OfficeUi.Text(string.Empty, "muted");
			card.DeadlineChip = OfficeUi.Chip(string.Empty, "clock");
			card.DeadlineChip.style.flexShrink = 0;
			card.Deadline = card.DeadlineChip.Q<Label>();
			line.Add(card.Progress);
			line.Add(card.DeadlineChip);
			details.Add(line);

			card.Recipe = OfficeUi.Callout(string.Empty, "recycle", "good");
			card.RecipeText = card.Recipe.Q<Label>();
			details.Add(card.Recipe);
			ActiveCard activeCard = card;
			card.NextAction = ActionButton("resolve-block", string.Empty, () =>
			{
				if (activeCard.Destination != null)
					_openTab(activeCard.Destination);
			});
			card.NextAction.style.alignSelf = Align.FlexStart;
			details.Add(card.NextAction);
			return details;
		}

		private VisualElement ActiveActions(CompanyOrderSnapshot order, OrderDefinition definition)
		{
			int id = order.Id;
			VisualElement actions = OfficeUi.Row("actions");
			if (order.Stage == OrderStage.Rework && order.ReusedModules != Capability.None)
				actions.Add(ActionButton("rebuild", _text.Get("rebuild"), () => _execute(new RebuildRecipeCommand(id))));

			if (order.Stage == OrderStage.Rework)
				actions.Add(ActionButton("retry", _text.Get("retry"), () => _execute(new RetryVerificationCommand(id)), true));

			actions.Add(
				ActionButton(
					"priority",
					_text.Get("priority", order.Priority + 1),
					() => _execute(new SetOrderPriorityCommand(id, (order.Priority + 1) % 3))
				)
			);
			if (definition.Subscription > 0)
			{
				string cancellation = _pendingCancellation == id
					? _text.Get("confirm", order.CancellationRefund)
					: _text.Get("cancel");
				Button cancel = ActionButton("cancel", cancellation, () => ConfirmCancellation(id));
				cancel.AddToClassList("rd-button--destructive");
				actions.Add(cancel);
			}

			return actions;
		}

		private void UpdateActive(ActiveCard card, CompanyOrderSnapshot order, CompanyAdvanceSnapshot report, long gameSeconds)
		{
			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			BlockReason reason = BlockReason.None;
			if (report?.Blocked != null)
				foreach (OrderBlock block in report.Blocked)
					if (block.OrderId == order.Id)
					{
						reason = block.Reason;
						break;
					}

			bool rework = order.Stage == OrderStage.Rework;
			card.Stage.text = _text.Get(order.Stage.ToString());
			SetTone(card.StageChip, rework ? "bad" : "info");

			int current = order.Stage switch
			{
				OrderStage.Research => 0,
				OrderStage.Development => 1,
				_ => 2
			};
			for (int index = 0; index < card.Steps.Length; index++)
			{
				card.Steps[index].EnableInClassList("step-done", index < current);
				card.Steps[index].EnableInClassList("step-current", index == current && !rework);
				card.Steps[index].EnableInClassList("step-bad", index == current && rework);
			}

			int total = OrderCatalog.StageWork(order.TemplateId, order.Stage, order.Rush, order.ReusedModules);
			float progress = total <= 0 ? 1f : 1f - order.RemainingWork / (float)total;
			OfficeUi.SetMeter(card.Meter, progress, rework ? "bad" : reason != BlockReason.None ? "warn" : null);
			card.Progress.text = reason == BlockReason.None
				? _text.Get("running", (order.RemainingWork + 5999) / 6000)
				: BlockText(reason);

			card.Destination = reason switch
			{
				BlockReason.QaStand => "build",
				BlockReason.NoWorker or BlockReason.NoDesk => "team",
				_ => null
			};
			card.NextAction.style.display = card.Destination == null ? DisplayStyle.None : DisplayStyle.Flex;
			if (card.Destination != null)
				card.NextAction.SetLabel(_text.Get(reason == BlockReason.QaStand ? "openBuild" : "openTeam"));

			long remaining = Math.Max(0, order.DueAt - gameSeconds);
			card.Deadline.text = order.Late ? _text.Get("late") : $"{remaining / 60:00}:{remaining % 60:00}";
			SetTone(card.DeadlineChip, order.Late ? "bad" : remaining * 4 <= definition.DueSeconds ? "warn" : null);

			bool reused = order.ReusedModules != Capability.None;
			card.Recipe.style.display = reused ? DisplayStyle.Flex : DisplayStyle.None;
			if (reused)
			{
				card.RecipeText.text = _text.Get(
					"recipeActive",
					CapabilitiesText(order.ReusedModules),
					OrderCatalog.WorkSaved(order.TemplateId, order.ReusedModules) / 6000d
				);
			}
		}

		private void ConfirmCancellation(int id)
		{
			if (_pendingCancellation == id)
			{
				_execute(new CancelOrderCommand(id));
				return;
			}

			_pendingCancellation = id;
			_refresh();
		}

		private static void SetTone(VisualElement chip, string tone)
		{
			foreach (string candidate in ChipTones)
				chip.EnableInClassList("chip-" + candidate, candidate == tone);
		}

		private static IEnumerable<Capability> Split(Capability mask) => Enum.GetValues(typeof(Capability)).Cast<Capability>()
			.Where(capability => capability != Capability.None && (mask & capability) != 0);

		private string CapabilitiesText(Capability mask) => string.Join(
			", ",
			Split(mask).Select(capability => _text.Get(capability.ToString()))
		);

		private string BlockText(BlockReason reason) => _text.Get(OfficeUi.BlockReasonKey(reason));

		private string ForecastBlockText(CompanyForecastScenario scenario, long horizonSeconds)
		{
			if (scenario.RejectionCode != null)
				return _text.Get(scenario.RejectionCode == "order.active_limit" ? "forecastActiveLimit" : "forecastUnavailable");

			return scenario.Blocker != BlockReason.None
				? BlockText(scenario.Blocker)
				: _text.Get("forecastHorizonBlocked", horizonSeconds / 60);
		}

		private static OfficeActionButton ActionButton(string name, string text, Action action, bool primary = false)
		{
			return OfficeUi.ActionButton(
				name,
				text,
				action,
				primary ? OfficeButtonVariant.Primary : OfficeButtonVariant.Secondary
			);
		}

		private sealed class ActiveCard
		{
			public OfficeActionButton NextAction;
			public string Destination;
			public VisualElement StageChip;
			public Label Stage;
			public VisualElement[] Steps;
			public VisualElement Meter;
			public Label Progress;
			public VisualElement DeadlineChip;
			public Label Deadline;
			public VisualElement Recipe;
			public Label RecipeText;
		}
	}
}
