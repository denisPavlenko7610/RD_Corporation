using System;
using System.Collections.Generic;
using System.Linq;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	internal sealed partial class OfficePanels
	{
		private readonly VisualElement _root;
		private readonly ILocalizationService _text;
		private readonly Action<CompanyCommand> _commit;
		private readonly Func<FurnitureKind, int, int, int, int, FurniturePlacementPreview> _previewPlacement;
		private readonly OfficeLayoutView _layout;
		private readonly string[] _tabs = { "orders", "team", "build", "platform", "operations", "city" };
		private readonly Dictionary<string, VisualElement> _badges = new();
		private CompanyQuerySnapshot _state;
		private CompanyAdvanceSnapshot _report;
		private string _tab;
		private string _renderKey;
		private FurnitureState _draft;
		private int _selected;
		private int _dismiss;

		public event Action TabSelected;

		public OfficePanels(
			VisualElement root,
			ILocalizationService text,
			OfficeLayoutView layout,
			Action<CompanyCommand> commit,
			Func<FurnitureKind, int, int, int, int, FurniturePlacementPreview> previewPlacement
		)
		{
			_root = root;
			_text = text;
			_commit = commit;
			_layout = layout;
			_previewPlacement = previewPlacement;
			foreach (string name in _tabs)
			{
				Button tab = _root.Q<Button>("tab-" + name);
				tab.text = _text.Get("tab-" + name);
				tab.focusable = true;
				tab.clicked += () => SelectTab(name);
				VisualElement badge = new() { pickingMode = PickingMode.Ignore };
				badge.AddToClassList("tab-badge");
				badge.style.display = DisplayStyle.None;
				tab.Add(badge);
				_badges[name] = badge;
			}

			_root.RegisterCallback<NavigationMoveEvent>(OnTabNavigationMove, TrickleDown.TrickleDown);
			_root.RegisterCallback<KeyDownEvent>(OnTabKeyDown, TrickleDown.TrickleDown);
			SelectTab("orders");
		}

		public void Render(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			_state = state;
			_report = report;
			UpdateBadges(state, report);
			if (_tab == "orders")
				return;

			string key = _tab switch
			{
				"team" => string.Join(
						",",
						state.Employees.Select(worker =>
							$"{worker.Id}:{worker.DeskId}:{worker.OrderId}:{worker.Skill}:{worker.TrainingEndsAt}:{worker.SupportDuty}"
						)
					) +
					"|" +
					string.Join(",", state.Orders.Where(order => order.Active).Select(order => order.Id)) +
					"|" +
					string.Join(
						",",
						report.Workers.Select(worker => $"{worker.EmployeeId}:{worker.OrderId}:{worker.Stage}")
					) +
					"|" +
					state.Furniture.Count +
					"|" +
					state.Cash + "|" + state.Chapter,
				"build" => string.Join(
						",",
						state.Furniture.Select(item => $"{item.Id}:{item.X}:{item.Z}:{item.Rotation}")
					) +
					"|" +
					string.Join(",", state.Employees.Select(worker => worker.DeskId)) +
					"|" +
					state.Cash + "|" + state.Expanded + "|" + state.Reputation + "|" + state.Chapter,
				"city" => CampaignKey(state),
				"operations" => OperationsKey(state) + "|" + string.Join(",", report.RunningOperations),
				_ => OperationsKey(state) + "|" + string.Join(",", state.Modules.Select(module => $"{module.Capability}:{module.Version}:{module.Debt}")) +
					"|" +
					string.Join(
						",",
						state.Orders.Where(order => order.Stage == OrderStage.Released).Select(order => order.Id)
					)
			};
			if (_renderKey == key)
				return;

			_renderKey = key;
			Draw();
		}

		internal void ResetCompanyView()
		{
			_draft = null;
			_selected = 0;
			_dismiss = 0;
			_state = null;
			SelectTab("orders");
			_root.Q<ScrollView>("ordersPane").scrollOffset = Vector2.zero;
		}

		internal void SelectTab(string key)
		{
			TabSelected?.Invoke();
			_tab = key;
			_root.Q<Label>("panelTitle").text = _text.Get(key == "orders" ? "board" : "tab-" + key);
			_renderKey = null;
			foreach (string name in _tabs)
			{
				VisualElement pane = _root.Q(name == "orders" ? "ordersPane" : name);
				bool selected = name == key;
				pane.style.display = selected ? DisplayStyle.Flex : DisplayStyle.None;
				Button tab = _root.Q<Button>("tab-" + name);
				tab.EnableInClassList("tab-selected", selected);
				tab.tabIndex = selected ? 0 : -1;
				_root.Q("panelGlyph").EnableInClassList("icon-" + name, selected);
				if (selected)
					OfficeUi.Pulse(pane, "pane-enter", 30);
			}

			if (key != "build")
				_layout.ShowPlacement(null, PlacementIssue.Valid);

			if (_state != null)
				Render(_state, _report);
		}

		private void OnTabNavigationMove(NavigationMoveEvent evt)
		{
			int current = TabIndex(evt.target as VisualElement);
			if (current < 0)
				return;

			int next = evt.direction switch
			{
				NavigationMoveEvent.Direction.Left => (current + _tabs.Length - 1) % _tabs.Length,
				NavigationMoveEvent.Direction.Right => (current + 1) % _tabs.Length,
				_ => -1
			};
			SelectTabFromKeyboard(next, evt);
		}

		private void OnTabKeyDown(KeyDownEvent evt)
		{
			if (TabIndex(evt.target as VisualElement) < 0)
				return;

			int next = evt.keyCode switch
			{
				KeyCode.Home => 0,
				KeyCode.End => _tabs.Length - 1,
				_ => -1
			};
			SelectTabFromKeyboard(next, evt);
		}

		private int TabIndex(VisualElement target)
		{
			while (target != null && target != _root)
			{
				if (target.name.StartsWith("tab-", StringComparison.Ordinal))
					return Array.IndexOf(_tabs, target.name.Substring("tab-".Length));
				target = target.parent;
			}

			return -1;
		}

		private void SelectTabFromKeyboard(int next, EventBase evt)
		{
			if (next < 0)
				return;

			evt.PreventDefault();
			evt.StopPropagation();
			string target = _tabs[next];
			SelectTab(target);
			_root.Q<Button>("tab-" + target).Focus();
		}

		private void Draw()
		{
			VisualElement panel = _root.Q(_tab);
			panel.Clear();
			switch (_tab)
			{
				case "team":
					DrawTeam(panel);
					break;

				case "build":
					DrawBuild(panel);
					break;

				case "platform":
					DrawVersions(panel);
					break;
				case "city":
					DrawCity(panel);
					break;
				case "operations":
					DrawOperations(panel);
					break;
			}
		}

		private void DrawTeam(VisualElement panel)
		{
			int desks = _state.Furniture.Count(item => item.Kind == FurnitureKind.Desk);
			panel.Add(Detail(_text.Get("staffPlaces", _state.Employees.Count, desks), "section"));
			CompanyOrderSnapshot[] active = _state.Orders.Where(order => order.Active).OrderBy(order => order.Id).ToArray();
			foreach (CompanyEmployeeSnapshot worker in _state.Employees.OrderBy(item => item.Id))
			{
				EmployeeDefinition definition = EmployeeCatalog.Get(worker.DefinitionId);
				VisualElement card = StaffCard(panel, definition, worker.Skill, "employee-");
				WorkerActivity activity = _report.Workers.FirstOrDefault(value => value.EmployeeId == worker.Id);
				string work = worker.TrainingEndsAt > 0
					? _text.Get("trainingNow")
					: worker.SupportDuty ? _text.Get("Support")
					: activity.Stage == OrderStage.Maintenance ? _text.Get("Maintenance")
					: activity.EmployeeId == 0
						? _text.Get("staffIdle")
						: _text.Get(
							"staffTask",
							Client(active.First(order => order.Id == activity.OrderId)),
							_text.Get(activity.Stage.ToString())
						);
				string tone = worker.TrainingEndsAt > 0 ? "train" :
					worker.SupportDuty || activity.EmployeeId != 0 ? "busy" : "idle";
				card.Add(StatusLine(work, tone));

				List<string> choices = new() { _text.Get("autoAssign") };
				CompanyOrderSnapshot[] assignable = definition.Role == EmployeeRole.SupportSpecialist
					? Array.Empty<CompanyOrderSnapshot>()
					: active;
				choices.AddRange(assignable.Select(Client));
				int selected = Array.FindIndex(assignable, order => order.Id == worker.OrderId) + 1;
				if (EmployeeCatalog.CanSupport(definition.Role))
				{
					choices.Add(_text.Get("Support"));
					if (worker.SupportDuty)
						selected = choices.Count - 1;
				}

				DropdownField assignment = new(choices, selected) { name = "assign-" + worker.Id };
				assignment.AddToClassList("team-drop");
				assignment.RegisterValueChangedCallback(change =>
					{
						int index = choices.IndexOf(change.newValue);
						if (index > assignable.Length)
							_commit(new SetSupportDutyCommand(worker.Id, true));
						else if (index >= 0)
							_commit(new AssignEmployeeCommand(worker.Id, index == 0 ? 0 : assignable[index - 1].Id));
					}
				);
				card.Add(assignment);
				CompanyFurnitureSnapshot[] availableDesks = _state.Furniture.Where(item =>
					item.Kind == FurnitureKind.Desk &&
					!_state.Employees.Any(other => other.Id != worker.Id && other.DeskId == item.Id)
				).ToArray();
				List<string> seats = availableDesks
					.Select(item => _text.Get("staffDesk", item.Id, item.X + 1, item.Z + 1)).ToList();
				DropdownField desk = new(seats, Array.FindIndex(availableDesks, item => item.Id == worker.DeskId))
				{
					name = "desk-" + worker.Id
				};
				desk.AddToClassList("team-drop");
				desk.SetEnabled(seats.Count > 1);
				desk.RegisterValueChangedCallback(change =>
					{
						int index = seats.IndexOf(change.newValue);
						if (index >= 0)
							_commit(new ChangeEmployeeDeskCommand(worker.Id, availableDesks[index].Id));
					}
				);
				card.Add(desk);
				VisualElement actions = Actions(card);
				Button train = Action(
					"train-" + worker.Id,
					_text.Get("train", worker.TrainingPrice),
					() => _commit(new TrainEmployeeCommand(worker.Id))
				);
				train.SetEnabled(
					worker.TrainingEndsAt == 0 &&
					worker.Skill < 5 &&
					_state.Cash >= worker.TrainingPrice
				);
				actions.Add(train);
				Button dismiss = Action(
					"dismiss-" + worker.Id,
					_text.Get(_dismiss == worker.Id ? "confirmDismiss" : "dismiss"),
					() =>
					{
						if (_dismiss == worker.Id)
						{
							_dismiss = 0;
							_commit(new DismissEmployeeCommand(worker.Id));
						}
						else
						{
							_dismiss = worker.Id;
							Draw();
						}
					}
				);
				dismiss.AddToClassList("rd-button--destructive");
				actions.Add(dismiss);
			}

			panel.Add(Detail(_text.Get("candidates"), "section"));
			bool freeDesk = desks > _state.Employees.Count;
			if (!freeDesk)
				panel.Add(OfficeUi.Callout(_text.Get("needDesk"), "warning", "warn"));

			foreach (EmployeeDefinition candidate in EmployeeCatalog.Candidates.Where(candidate =>
					EmployeeCatalog.CanRecruit(candidate, _state.Chapter) && !_state.Employees.Any(worker => worker.DefinitionId == candidate.Id)
				))
			{
				VisualElement card = StaffCard(panel, candidate, candidate.Skill, "candidate-");
				VisualElement actions = Actions(card);
				Button hire = Action(
					"hire-" + candidate.Id,
					_text.Get("hire", candidate.Fee),
					() => _commit(new HireEmployeeCommand(candidate.Id)),
					true
				);
				hire.SetEnabled(freeDesk && _state.Cash >= candidate.Fee);
				actions.Add(hire);
			}
		}

		private VisualElement StaffCard(VisualElement parent, EmployeeDefinition definition, int skill, string prefix)
		{
			string name = _text.Get("employee-" + definition.Id);
			VisualElement card = Card(
				parent,
				name,
				prefix + definition.Id,
				_text.Get("roleLevel", _text.Get(definition.Role.ToString()), skill),
				OfficeUi.Avatar(OfficeUi.Initials(name), definition.Id),
				OfficeUi.Pips(skill, 5)
			);
			VisualElement chips = OfficeUi.Row("chips");
			chips.Add(OfficeUi.Chip(_text.Get("salaryChip", definition.Salary), "coin"));
			chips.Add(OfficeUi.Chip(_text.Get(definition.Trait.ToString()), "star", "violet"));
			card.Add(chips);
			return card;
		}

		private static OfficeStatusChip StatusLine(string text, string tone)
		{
			string icon = tone switch
			{
				"train" => "flask",
				"busy" => "clock",
				_ => "check"
			};
			OfficeStatusTone status = tone switch
			{
				"train" => OfficeStatusTone.Info,
				"busy" => OfficeStatusTone.Warning,
				_ => OfficeStatusTone.Success
			};

			return new OfficeStatusChip(text, icon, status) { name = "staff-status" };
		}

		private void DrawBuild(VisualElement panel)
		{
			FurnitureState ghost = _draft?.X >= 0 ? _draft : null;
			FurniturePlacementPreview placement = ghost == null
				? null
				: _previewPlacement(ghost.Kind, ghost.X, ghost.Z, ghost.Rotation, ghost.Id);
			PlacementIssue issue = placement?.Issue ?? PlacementIssue.MissingItem;
			IReadOnlyList<(int X, int Z)> route = placement?.Route ?? Array.Empty<(int, int)>();

			_layout.ShowPlacement(ghost, issue, route);
			if (_draft != null)
				DrawDraft(panel, ghost, issue, placement?.Effects);
			else
				panel.Add(OfficeUi.Callout(_text.Get("buildHint"), "build", "info"));

			if (!_state.Expanded)
			{
				Button expand = Action(
					"expand-office",
					_text.Get(
						"expansion",
						_state.ExpansionCost,
						_state.ExpansionReputationRequired
					),
					() => _commit(new ExpandOfficeCommand()),
					true
				);
				expand.AddToClassList("wide");
				expand.SetEnabled(
					_state.Reputation >= _state.ExpansionReputationRequired &&
					_state.Cash >= _state.ExpansionCost
				);
				panel.Add(expand);
			}

			VisualElement catalogue = new();
			catalogue.AddToClassList("tile-grid");
			panel.Add(catalogue);
			foreach (FurnitureKind kind in Enum.GetValues(typeof(FurnitureKind)))
			{
				if (!_state.FurnitureUnlocked(kind))
					continue;

				FurnitureKind chosen = kind;
				Button tile = new(() =>
					{
						_draft = new FurnitureState { Kind = chosen, X = -1, Z = -1 };
						_selected = 0;
						Draw();
					}
				) { name = "build-" + kind };
				tile.AddToClassList("tile");
				tile.AddToClassList("tile-" + kind);
				tile.EnableInClassList("tile-selected", _draft?.Kind == kind && _draft.Id == 0);
				tile.Add(OfficeUi.Text(_text.Get("mark-" + kind), "tile-mark"));
				tile.Add(OfficeUi.Text(_text.Get(kind.ToString()), "tile-name"));
				tile.Add(OfficeUi.Text(_text.Get("priceChip", _state.FurniturePrice(kind)), "tile-price"));
				catalogue.Add(tile);
			}

			VisualElement grid = new();
			grid.AddToClassList("grid");
			for (int z = OfficeGrid.Depth - 1; z >= 0; z--)
			{
				VisualElement row = new();
				row.AddToClassList("grid-row");
				for (int x = 0; x < OfficeGrid.Columns(_state.Expanded); x++)
				{
					Button cell = GridCell(x, z, ghost, issue);
					cell.EnableInClassList("grid-route", route.Contains((x, z)));
					row.Add(cell);
				}

				grid.Add(row);
			}

			panel.Add(grid);
			CompanyFurnitureSnapshot existing = _state.Furniture.FirstOrDefault(item => item.Id == _selected);
			if (_draft == null && existing.Id != 0)
			{
				VisualElement card = Card(
					panel,
					_text.Get(existing.Kind.ToString()),
					"selected-furniture",
					accent: "card-accent"
				);
				VisualElement actions = Actions(card);
				actions.Add(
					Action(
						"move-" + existing.Id,
						_text.Get("move"),
						() =>
						{
							_draft = new FurnitureState
							{
								Id = existing.Id, Kind = existing.Kind, X = existing.X, Z = existing.Z,
								Rotation = existing.Rotation
							};
							Draw();
						},
						true
					)
				);
				Button sell = Action(
					"sell-" + existing.Id,
					_text.Get("sell", _state.FurnitureSaleValue(existing.PaidPrice)),
					() =>
					{
						_selected = 0;
						_commit(new SellFurnitureCommand(existing.Id));
					}
				);
				sell.AddToClassList("rd-button--destructive");
				sell.SetEnabled(!_state.Employees.Any(worker => worker.DeskId == existing.Id));
				actions.Add(sell);
			}
		}

		private void DrawDraft(
			VisualElement panel,
			FurnitureState ghost,
			PlacementIssue issue,
			IReadOnlyList<CompanyLayoutEffectSnapshot> effects
		)
		{
			string tone = issue switch
			{
				PlacementIssue.Valid => "good",
				PlacementIssue.MissingItem => "info",
				PlacementIssue.Unaffordable or PlacementIssue.Locked => "warn",
				_ => "bad"
			};
			VisualElement mark = OfficeUi.Text(_text.Get("mark-" + _draft.Kind), "tile-mark");
			mark.AddToClassList("tile-" + _draft.Kind);
			VisualElement card = Card(
				panel,
				_text.Get(_draft.Kind.ToString()),
				"draft-card",
				_text.Get("placementCost", _draft.Id == 0 ? _state.FurniturePrice(_draft.Kind) : 0),
				mark,
				accent: "card-accent"
			);
			card.Add(
				OfficeUi.Callout(_text.Get("place-" + issue), issue == PlacementIssue.Valid ? "check" : "warning", tone)
			);
			if (effects != null)
				foreach (CompanyLayoutEffectSnapshot effect in effects)
					card.Add(
						OfficeUi.Callout(
							_text.Get(
								"placementEffect",
								_text.Get("employee-" + effect.Employee),
								_text.Get(effect.Stage.ToString()),
								effect.Delta
							),
							"trend",
							effect.Delta >= 0 ? "good" : "warn"
						)
					);

			VisualElement actions = Actions(card);
			actions.Add(
				Action(
					"rotate",
					_text.Get("rotate"),
					() =>
					{
						_draft.Rotation = (_draft.Rotation + 1) % 4;
						Draw();
					}
				)
			);
			Button confirm = Action(
				"confirm-build",
				_text.Get(_draft.Id == 0 ? "place" : "confirmMove"),
				() => ConfirmPlacement(ghost),
				true
			);
			confirm.SetEnabled(issue == PlacementIssue.Valid);
			actions.Add(confirm);
			actions.Add(
				Action(
					"cancel-build",
					_text.Get("closePlacement"),
					() =>
					{
						_draft = null;
						Draw();
					}
				)
			);
		}

		private Button GridCell(int x, int z, FurnitureState ghost, PlacementIssue issue)
		{
			CompanyFurnitureSnapshot occupied = _state.Furniture.FirstOrDefault(item => item.Covers(x, z));
			bool hasFurniture = occupied.Id != 0;
			string caption = (x, z) == OfficeGrid.Entrance ? _text.Get("entry")
				: !hasFurniture ? "·" : _text.Get("mark-" + occupied.Kind);
			Button button = new(() => ChooseCell(x, z)) { name = $"cell-{x}-{z}", text = caption };
			button.tooltip = !hasFurniture
				? _text.Get("gridCell", x + 1, z + 1)
				: _text.Get(occupied.Kind.ToString());
			button.AddToClassList("grid-cell");
			button.EnableInClassList("grid-occupied", hasFurniture);
			if (hasFurniture)
				button.AddToClassList("cell-" + occupied.Kind);

			button.EnableInClassList("grid-entrance", (x, z) == OfficeGrid.Entrance);
			if (ghost != null && OfficeGrid.Covers(ghost, x, z))
				button.AddToClassList(issue == PlacementIssue.Valid ? "grid-valid" : "grid-invalid");
			if (ghost != null && ghost.Kind != FurnitureKind.Partition && OfficeGrid.Approach(ghost) == (x, z))
				button.AddToClassList("grid-approach");
			return button;
		}

		public void ChooseCell(int x, int z)
		{
			if (_tab != "build" ||
				_state == null ||
				x < 0 ||
				x >= OfficeGrid.Columns(_state.Expanded) ||
				z < 0 ||
				z >= OfficeGrid.Depth ||
				!_root.Q("deskPanel").enabledInHierarchy)
				return;

			if (_draft == null)
				_selected = _state.Furniture.FirstOrDefault(item => item.Covers(x, z)).Id;
			else
				(_draft.X, _draft.Z) = (x, z);

			Draw();
		}

		private void ConfirmPlacement(FurnitureState item)
		{
			_draft = null;
			_selected = 0;
			Draw();
			if (item.Id == 0)
				_commit(new BuildFurnitureCommand(item.Kind, item.X, item.Z, item.Rotation));
			else
				_commit(new MoveFurnitureCommand(item.Id, item.X, item.Z, item.Rotation));
		}

		private void DrawVersions(VisualElement panel)
		{
			if (_state.Modules.Count == 0)
				panel.Add(OfficeUi.EmptyState(_text.Get("platformLocked"), "platform"));

			foreach (CompanyModuleSnapshot module in _state.Modules.OrderBy(item => item.Capability))
			{
				string capability = _text.Get(module.Capability.ToString());
				VisualElement card = Card(
					panel,
					capability,
					"module-" + module.Capability + (module.Version == 1 ? string.Empty : "-" + module.Version),
					_text.Get("moduleVersion", module.Version),
					OfficeUi.Avatar(OfficeUi.Initials(capability), OfficeUi.ColorOf(module.Capability.ToString()))
				);
				VisualElement debt = OfficeUi.Row("split-row");
				debt.Add(Detail(_text.Get("moduleDebt", module.Debt), "muted"));
				card.Add(debt);
				card.Add(
					OfficeUi.Meter(
						module.Debt / 100f,
						module.Debt >= 60 ? "bad" : module.Debt >= 30 ? "warn" : "good",
						tall: true
					)
				);
				DrawVersionActions(card, module);
				CompanyOrderSnapshot[] clients = _state.Orders.Where(order =>
					order.IsClient &&
					order.Pins.Any(pin => pin.Capability == module.Capability && pin.Version == module.Version)
				).ToArray();
				if (clients.Length == 0)
					card.Add(Detail(_text.Get("noModuleClients"), "card-sub"));
				else
				{
					card.Add(Detail(_text.Get("moduleClients"), "card-sub"));
					VisualElement chips = OfficeUi.Row("chips");
					foreach (CompanyOrderSnapshot client in clients)
						chips.Add(OfficeUi.Chip(Client(client), "person"));

					card.Add(chips);
				}
			}
		}

		private string Client(CompanyOrderSnapshot order) => _text.Get(OrderCatalog.Get(order.TemplateId).ClientKey);

		private void UpdateBadges(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			SetBadge("operations", state.Notice != null || report.WaitingSupport > 0);
			SetBadge(
				"build",
				!state.Expanded &&
				state.Reputation >= state.ExpansionReputationRequired &&
				state.Cash >= state.ExpansionCost
			);
			SetBadge("platform", state.Modules.Any(module => module.Debt >= 60));
		}

		private void SetBadge(string tab, bool visible) =>
			_badges[tab].style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

		private static VisualElement Card(
			VisualElement parent,
			string title,
			string name,
			string subtitle = null,
			VisualElement lead = null,
			VisualElement trailing = null,
			string accent = null
		)
		{
			VisualElement card = new() { name = name };
			card.AddToClassList("card");
			if (accent != null)
				card.AddToClassList(accent);

			VisualElement head = OfficeUi.Row("card-head");
			if (lead != null)
				head.Add(lead);

			VisualElement titles = new();
			titles.AddToClassList("card-titles");
			titles.Add(Detail(title, "card-title"));
			if (subtitle != null)
				titles.Add(Detail(subtitle, "card-sub"));

			head.Add(titles);
			if (trailing != null)
				head.Add(trailing);

			card.Add(head);
			parent.Add(card);
			return card;
		}

		private static VisualElement Actions(VisualElement parent)
		{
			VisualElement row = new();
			row.AddToClassList("actions");
			parent.Add(row);
			return row;
		}

		private static Label Detail(string text, string className = "card-text")
		{
			Label label = new(text);
			label.AddToClassList(className);
			return label;
		}

		private static Button Action(string name, string title, Action action, bool primary = false)
		{
			return OfficeUi.ActionButton(
				name,
				title,
				action,
				primary ? OfficeButtonVariant.Primary : OfficeButtonVariant.Secondary
			);
		}
	}
}