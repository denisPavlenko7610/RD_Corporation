using System;
using System.Linq;
using RD.Localization;
using RD.Tutorials;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	internal sealed class OfficeTutorial : IDisposable
	{
		private const string TutorialId = "office-intro-v1";
		private readonly VisualElement _root;
		private readonly OfficePanels _panels;
		private readonly ILocalizationService _text;
		private readonly TutorialService _service;
		private readonly TutorialDefinition _definition;
		private VisualElement _highlight;
		private IVisualElementScheduledItem _pulse;
		private CompanyQuerySnapshot _state;
		private bool _replay;
		private bool _inspectedPlatform;

		public OfficeTutorial(VisualElement root, OfficePanels panels, ILocalizationService text, TutorialService service)
		{
			_root = root;
			_panels = panels;
			_text = text;
			_service = service;
			_definition = TutorialDefinition.CreateRuntime(TutorialId,
				Step("welcome", true), Step("qa"), Step("order"), Step("release"),
				Step("library"), Step("reuse"), Step("city", true));
			OfficeActionButton help = OfficeUi.IconButton(
				"tutorialHelp",
				"help",
				_text.Get("tutorialHelp"),
				_text.Get("tutorialHelp"),
				OpenHelp
			);
			help.AddToClassList("tool-button");
			_root.Q("officeTools").Add(help);
			_root.Q<Button>("tutorialAction").clicked += Act;
			_root.Q<Button>("tutorialSkip").clicked += () =>
			{
				_service.Skip();
				Refresh();
			};
			Refresh();
		}

		public void Start(CompanyQuerySnapshot state)
		{
			_state = state;
			if (_service.Start(_definition) && (state.HasQaStand || state.Orders.Any(order => order.Active || Released(order))))
			{
				_service.CompleteCurrentStep();
			}

			Observe(state);
		}

		public void RestartForNewCompany(CompanyQuerySnapshot state)
		{
			_service.Cancel();
			_service.ResetFinished(_definition);
			_replay = false;
			_inspectedPlatform = false;
			Start(state);
		}

		public void Observe(CompanyQuerySnapshot state)
		{
			_state = state;
			if (!_replay)
			{
				while (
					_service.TryGetCurrentStep(out TutorialStepState step) &&
					IsDone(step.Step.Id) &&
					_service.TryCompleteStep(step.Step.Id)
				) { }
			}

			Refresh();
		}

		public void Refresh()
		{
			string helpLabel = _text.Get("tutorialHelp");
			OfficeActionButton help = _root.Q<OfficeActionButton>("tutorialHelp");
			help.SetLabel(helpLabel);
			help.SetTooltip(helpLabel);
			VisualElement card = _root.Q("tutorialCard");
			bool active = _service.TryGetCurrentStep(out TutorialStepState state);
			card.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
			if (!active)
			{
				Highlight(null);
				return;
			}

			string id = state.Step.Id;
			_root.Q<Label>("tutorialProgress").text = _text.Get("tutorialProgress", state.Index + 1, state.StepCount);
			ShowStepDots(state.Index, state.StepCount);
			_root.Q<Label>("tutorialTitle").text = _text.Get(state.Step.TitleKey);
			_root.Q<Label>("tutorialText").text = _text.Get(state.Step.DescriptionKey);
			Button action = _root.Q<Button>("tutorialAction");
			action.text = _text.Get(_replay ? (state.IsLast ? "tutorialFinish" : "tutorialNext") : "tutorialAction-" + id);
			_root.Q<Button>("tutorialSkip").text = _text.Get("tutorialSkip");
			Highlight(_replay || _state == null ? null : Target(id));
		}

		private void OpenHelp()
		{
			if (!_service.IsActive && _state != null)
			{
				_replay = _service.IsFinished(_definition);
				if (_replay)
				{
					// A review never changes company state.
					_service.Start(_definition, allowReplay: true);
					Refresh();
				}
				else
				{
					Start(_state);
				}
			}
		}

		private void Act()
		{
			if (!_service.TryGetCurrentStep(out TutorialStepState step))
			{
				return;
			}

			if (_replay)
			{
				_service.CompleteCurrentStep();
				Refresh();
				return;
			}

			switch (step.Step.Id)
			{
				case "welcome":
					_service.CompleteCurrentStep();
					break;
				case "qa":
					_panels.OpenTutorialTab(HasShortcut() ? "orders" : "build");
					break;
				case "library":
					_panels.OpenTutorialTab("platform");
					_inspectedPlatform = true;
					break;
				case "city":
					_panels.OpenTutorialTab("city");
					_service.CompleteCurrentStep();
					break;
				default:
					_panels.OpenTutorialTab("orders");
					break;
			}

			Observe(_state);
		}

		private bool IsDone(string id) => id switch
		{
			"qa" => _state.HasQaStand || _state.Orders.Any(Released),
			"order" => _state.Orders.Any(order => order.TemplateId != OrderCatalog.RescueId && (order.Active || Released(order))),
			"release" => _state.Orders.Any(Released),
			"library" => _inspectedPlatform || _state.Orders.Any(order => order.ReusedModules != Capability.None),
			"reuse" => _state.Orders.Any(order => order.ReusedModules != Capability.None && (order.Active || Released(order))),
			_ => false
		};

		private VisualElement Target(string id)
		{
			if (id == "qa")
			{
				return HasShortcut() && Visible(_root.Q<Button>("qa")) ? _root.Q<Button>("qa") : _root.Q<Button>("tab-build");
			}

			if (id is "order" or "reuse")
			{
				CompanyOrderSnapshot order = _state.Orders.FirstOrDefault(item => item.Stage == OrderStage.Offered &&
					item.TemplateId != OrderCatalog.RescueId && item.OfferVisible &&
					(id == "order" || item.Recipe.Reused != Capability.None));
				Button accept = order.Id == 0 ? null : _root.Q("order-" + order.Id)?.Q<Button>("accept");
				return Visible(accept) ? accept : _root.Q<Button>("tab-orders");
			}

			return id switch
			{
				"release" => _root.Q<Button>("tab-orders"),
				"library" => _root.Q<Button>("tab-platform"),
				"city" => _root.Q<Button>("tab-city"),
				_ => null
			};
		}

		private bool HasShortcut() => _state.QaStandPlacement == PlacementIssue.Valid;

		private static bool Visible(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.style.display == DisplayStyle.None)
				{
					return false;
				}
			}

			return element != null;
		}

		private void ShowStepDots(int index, int count)
		{
			VisualElement dots = _root.Q("tutorialDots");
			if (dots.childCount != count)
			{
				dots.Clear();
				for (int step = 0; step < count; step++)
				{
					VisualElement dot = new();
					dot.AddToClassList("step-dot");
					dots.Add(dot);
				}
			}

			for (int step = 0; step < count; step++)
			{
				dots[step].EnableInClassList("step-dot-done", step < index);
				dots[step].EnableInClassList("step-dot-current", step == index);
			}
		}

		private void Highlight(VisualElement target)
		{
			if (_highlight == target)
			{
				return;
			}

			_pulse?.Pause();
			_highlight?.RemoveFromClassList("tutorial-focus");
			_highlight?.RemoveFromClassList("tutorial-pulse");
			_highlight = target;
			_highlight?.AddToClassList("tutorial-focus");
			if (_highlight != null)
			{
				_pulse = _highlight.schedule.Execute(() => _highlight?.ToggleInClassList("tutorial-pulse")).Every(800);
			}
		}

		private static bool Released(CompanyOrderSnapshot order) =>
			order.Stage == OrderStage.Released && order.TemplateId != OrderCatalog.RescueId;

		private static TutorialStep Step(string id, bool manual = false) => new TutorialStep(id)
			.WithTitleKey("tutorialTitle-" + id).WithDescriptionKey("tutorialText-" + id)
			.WithCompletionMode(manual ? TutorialStepCompletionMode.ClickToContinue : TutorialStepCompletionMode.GameAction);

		public void Dispose()
		{
			_pulse?.Pause();
			_root.Q<OfficeActionButton>("tutorialHelp")?.Dispose();
			if (_service.IsActive)
			{
				_service.Cancel();
			}

			UnityEngine.Object.Destroy(_definition);
		}
	}
}
