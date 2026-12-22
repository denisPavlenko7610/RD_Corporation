using System;
using System.Collections.Generic;
using System.Linq;
using RD.Localization;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	/// <summary>Full-screen planning of a new game. The draft survives closing until it is created or discarded.</summary>
	public sealed class OfficeGameWizard
	{
		private readonly VisualElement _root;
		private readonly VisualElement _wizard;
		private readonly TextField _name;
		private readonly SliderInt _price;
		private readonly SliderInt _gameplay;
		private readonly SliderInt _technology;
		private readonly SliderInt _presentation;
		private readonly Button _create;
		private readonly Label _error;
		private readonly ILocalizationService _text;
		private readonly GameDesignCatalog _catalog;
		private readonly Func<GameDesignRecipe, ProjectForecast> _forecast;
		private readonly Action<bool> _openChanged;
		private GameDesignRecipe _recipe;
		private string _rejection;

		public OfficeGameWizard(VisualElement root, ILocalizationService text, CompanyBalance balance,
			Func<GameDesignRecipe, ProjectForecast> forecast, Action<CreateProjectCommand> create, Action<bool> openChanged)
		{
			_root = root;
			_text = text;
			_catalog = balance.Content.GameDesign;
			_forecast = forecast;
			_openChanged = openChanged;
			_wizard = root.Q("wizard");
			_name = _wizard.Q<TextField>("wizardName");
			_price = _wizard.Q<SliderInt>("wizardPrice");
			_gameplay = _wizard.Q<SliderInt>("wizardGameplay");
			_technology = _wizard.Q<SliderInt>("wizardTechnology");
			_presentation = _wizard.Q<SliderInt>("wizardPresentation");
			_create = _wizard.Q<Button>("wizardCreate");
			_error = _wizard.Q<Label>("wizardError");
			_recipe = CreateDraft();

			_name.RegisterValueChangedCallback(_ => Edited());
			_price.RegisterValueChangedCallback(evt => { _recipe.Price = evt.newValue; Edited(); });
			_gameplay.RegisterValueChangedCallback(evt => { _recipe.GameplayPriority = evt.newValue; Edited(); });
			_technology.RegisterValueChangedCallback(evt => { _recipe.TechnologyPriority = evt.newValue; Edited(); });
			_presentation.RegisterValueChangedCallback(evt => { _recipe.PresentationPriority = evt.newValue; Edited(); });
			_create.clicked += () => create(new CreateProjectCommand(_name.value, _recipe));
			_wizard.Q<Button>("wizardClose").clicked += Close;
			_wizard.Q<Button>("wizardDiscard").clicked += () =>
			{
				Discard();
				Close();
			};
			_wizard.RegisterCallback<NavigationCancelEvent>(_ => Close());
			_wizard.RegisterCallback<GeometryChangedEvent>(evt =>
				_wizard.EnableInClassList("portrait-wizard", evt.newRect.height > evt.newRect.width));
		}

		public bool IsOpen => _wizard.ClassListContains("wizard-open");

		public void Open()
		{
			if (IsOpen)
			{
				return;
			}

			_wizard.AddToClassList("wizard-open");
			SetOfficeEnabled(false);
			_openChanged(true);
			Refresh();
			_name.schedule.Execute(() => _name.Focus());
		}

		public void Close()
		{
			if (!IsOpen)
			{
				return;
			}

			_wizard.RemoveFromClassList("wizard-open");
			SetOfficeEnabled(true);
			_openChanged(false);
			_root.Q<Button>("new-game")?.Focus();
		}

		// Keeps keyboard navigation inside the wizard while it covers the office.
		private void SetOfficeEnabled(bool enabled)
		{
			_root.Q("officeLayout").SetEnabled(enabled);
			_root.Q("dockBar").SetEnabled(enabled);
		}

		public void Discard()
		{
			_recipe = CreateDraft();
			_rejection = null;
			_name.SetValueWithoutNotify(string.Empty);
		}

		public void Complete(CommandResult result)
		{
			if (result.Succeeded)
			{
				Discard();
				Close();
				return;
			}

			_rejection = "errorCreate";
			Refresh();
		}

		public void Render(CompanyQuerySnapshot state)
		{
			if (IsOpen)
			{
				Refresh();
			}
		}

		private GameDesignRecipe CreateDraft()
		{
			GameDesignRecipe recipe = _catalog.CreateDefaultRecipe();

			// The genre's preferred split is something the player discovers, so the draft starts neutral.
			recipe.GameplayPriority = 40;
			recipe.TechnologyPriority = 30;
			recipe.PresentationPriority = 30;
			return recipe;
		}

		private void Edited()
		{
			_rejection = null;
			Refresh();
		}

		private void Refresh()
		{
			Set("wizardTitle", "wizardTitle");
			Set("wizardNameLabel", "wizardName");
			Set("wizardAudienceLabel", "wizardAudience");
			Set("wizardPriceLabel", "wizardPrice");
			Set("wizardGenreLabel", "wizardGenre");
			Set("wizardTopicLabel", "wizardTopic");
			Set("wizardPriorityLabel", "wizardPriorities");
			Set("wizardForecastLabel", "wizardForecast");
			_wizard.Q<Button>("wizardClose").text = _text.Get("wizardClose");
			_wizard.Q<Button>("wizardDiscard").text = _text.Get("wizardDiscard");
			_create.text = _text.Get("wizardCreate");

			Choices("wizardGenres", "genre", _catalog.DemoGenres.Select(item => item.Id), _recipe.GenreId,
				id => _recipe.GenreId = id);
			Choices("wizardTopics", "topic", _catalog.DemoTopics.Select(item => item.Id), _recipe.TopicId,
				id => _recipe.TopicId = id);
			Choices("wizardAudiences", "audience", _catalog.Audiences.Select(item => item.Id), _recipe.AudienceId,
				id => _recipe.AudienceId = id);

			_price.label = _recipe.Price + " " + _text.Get("currency");
			_price.SetValueWithoutNotify(_recipe.Price);
			Priority(_gameplay, "priorityGameplay", _recipe.GameplayPriority);
			Priority(_technology, "priorityTechnology", _recipe.TechnologyPriority);
			Priority(_presentation, "priorityPresentation", _recipe.PresentationPriority);
			int total = _recipe.GameplayPriority + _recipe.TechnologyPriority + _recipe.PresentationPriority;
			_wizard.Q<Label>("wizardTotal").text = _text.Get("priorityTotal", total);

			RenderForecast();

			string error = total != 100 ? "errorPriorities"
				: !ProjectRules.IsValidTitle(_name.value.Trim()) ? "errorTitle"
				: _rejection;
			_create.SetEnabled(error == null || error == _rejection);
			_error.text = error == null ? string.Empty : _text.Get(error);
			_error.style.display = error == null ? DisplayStyle.None : DisplayStyle.Flex;
		}

		private void RenderForecast()
		{
			VisualElement rows = _wizard.Q("wizardForecast");
			rows.Clear();
			ProjectForecast forecast = _forecast(_recipe);
			if (forecast == null || !_catalog.TryGetProjectSize(_recipe.SizeId, out ProjectSizeContentDefinition size))
			{
				return;
			}

			Row(rows, "wizardPlatform", _text.Get("platform-" + _recipe.PlatformId));
			Row(rows, "wizardSize", _text.Get("size-" + _recipe.SizeId));
			Row(rows, "wizardTeam", _text.Get("wizardTeamRange", size.MinimumTeam, size.RecommendedMaximumTeam));
			Row(rows, "wizardCost", _text.Get("budget", forecast.UpfrontCost));
			Row(rows, "wizardWork", _text.Get("wizardWorkUnits", forecast.WorkUnits));
			Row(rows, "wizardTime", forecast.EstimatedWeeks > 0
				? _text.Get("wizardWeeks", forecast.EstimatedWeeks)
				: _text.Get("wizardNoTime"));
			foreach (ProjectNeeds need in Enum.GetValues(typeof(ProjectNeeds)).Cast<ProjectNeeds>())
			{
				if (need != ProjectNeeds.None && (forecast.Missing & need) != 0)
				{
					rows.Add(OfficeUi.Callout(_text.Get("wizardNeed" + need), "warning", "warn"));
				}
			}

			rows.Add(OfficeUi.Text(_text.Get("wizardNote"), "muted"));
		}

		private void Choices(string container, string prefix, IEnumerable<string> ids, string selected, Action<string> select)
		{
			VisualElement row = _wizard.Q(container);
			foreach (string id in ids)
			{
				string name = prefix + "-" + id;
				Button button = row.Q<Button>(name);
				if (button == null)
				{
					button = new Button(() => { select(id); Edited(); }) { name = name };
					button.AddToClassList("choice");
					row.Add(button);
				}

				button.text = _text.Get(name);
				button.EnableInClassList("choice-selected", id == selected);
			}
		}

		private void Priority(SliderInt slider, string key, int value)
		{
			slider.label = _text.Get(key) + " " + value;
			slider.SetValueWithoutNotify(value);
		}

		private void Set(string label, string key) => _wizard.Q<Label>(label).text = _text.Get(key);

		private void Row(VisualElement rows, string key, string value)
		{
			VisualElement row = OfficeUi.Row("forecast-row");
			row.Add(OfficeUi.Text(_text.Get(key), "muted"));
			row.Add(OfficeUi.Text(value, "forecast-value"));
			rows.Add(row);
		}
	}
}
