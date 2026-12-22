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
		private int _confirmSell;
		private int _confirmStore;
		private int _dismiss;
		private FurnitureCategory? _buildCategory;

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
			{
				return;
			}

			string key = _tab switch
			{
				"team" => string.Join(
						",",
						state.Employees.Select(worker =>
							$"{worker.Id}:{worker.Name}:{worker.AvatarId}:{worker.Role}:{worker.Trait.Id}:{worker.Trait.EffectType}:{worker.Trait.AmountBasisPoints}:{worker.DeskId}:{worker.OrderId}:{worker.Skill}:{worker.Salary}:{worker.TrainingEndsAt}:{worker.MentorId}:{worker.Motivation}:{worker.Fatigue}:{worker.Resting}:{worker.SupportDuty}"
						)
					) +
					"|" + state.CrunchEndsAt +
					"|" + string.Join(",", state.Candidates.Select(candidate =>
						$"{candidate.Id}:{candidate.Name}:{candidate.AvatarId}:{candidate.Role}:{candidate.Trait.Id}:{candidate.Trait.EffectType}:{candidate.Trait.AmountBasisPoints}:{candidate.Skill}:{candidate.Salary}:{candidate.Fee}")) +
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
					string.Join(",", state.StoredFurniture.Select(item => item.Id)) + "|" + state.CanUndoFurniture +
					"|" + _confirmSell + ":" + _confirmStore + "|" +
					string.Join(",", state.Employees.Select(worker => worker.DeskId)) +
					"|" +
					state.Cash + "|" + state.Expanded + "|" + state.Reputation + "|" + state.Chapter + "|" +
					string.Join(",", state.Catalog.Where(item => item.Unlocked).Select(item => item.Kind)),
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
			{
				return;
			}

			_renderKey = key;
			Draw();
		}

		internal void ResetCompanyView()
		{
			_draft = null;
			_selected = 0;
			_confirmSell = 0;
			_confirmStore = 0;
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
				{
					OfficeUi.Pulse(pane, "pane-enter", 30);
				}
			}

			if (key != "build")
			{
				_layout.ShowPlacement(null, PlacementIssue.Valid);
			}

			if (_state != null)
			{
				Render(_state, _report);
			}
		}

		private void OnTabNavigationMove(NavigationMoveEvent evt)
		{
			int current = TabIndex(evt.target as VisualElement);
			if (current < 0)
			{
				return;
			}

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
			{
				return;
			}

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
				{
					return Array.IndexOf(_tabs, target.name.Substring("tab-".Length));
				}
				target = target.parent;
			}

			return -1;
		}

		private void SelectTabFromKeyboard(int next, EventBase evt)
		{
			if (next < 0)
			{
				return;
			}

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
			int desks = _state.Furniture.Count(item => OfficeGrid.IsWorkplace(item.Kind));
			panel.Add(Detail(_text.Get("staffPlaces", _state.Employees.Count, desks), "section"));
			if (_state.HasWellbeingRules)
			{
				panel.Add(Detail(_text.Get("team.crunch.effect", _state.CrunchRateBasisPoints / 100,
					_state.MotivationCrunchLoss, _state.CrunchFatigueGain), "card-sub"));
				panel.Add(Detail(_text.Get("team.rest.effect", _state.FatigueRestRecovery), "card-sub"));
				bool crunchActive = _state.CrunchEndsAt > _state.GameSeconds;
				Button crunch = Action("team-crunch", _text.Get(crunchActive ? "team.crunch.end" : "team.crunch.start"),
					() => _commit(new SetTeamCrunchCommand(!crunchActive)));
				crunch.SetEnabled(crunchActive || _state.CanStartTeamCrunch);
				panel.Add(crunch);
				if (crunchActive)
				{
					panel.Add(StatusLine(_text.Get("team.crunch.active", _state.CrunchWeeksRemaining), "busy"));
				}
			}

			CompanyOrderSnapshot[] active = _state.Orders.Where(order => order.Active).OrderBy(order => order.Id).ToArray();
			foreach (CompanyEmployeeSnapshot worker in _state.Employees.OrderBy(item => item.Id))
			{
				VisualElement card = StaffCard(panel, worker.Name, worker.AvatarId, worker.Id,
					worker.Role, worker.Skill, worker.Salary, worker.Trait, "employee-");
				WorkerActivity activity = _report.Workers.FirstOrDefault(value => value.EmployeeId == worker.Id);
				CompanyEmployeeSnapshot mentor = _state.Employees.FirstOrDefault(value => value.Id == worker.MentorId);
				string work = worker.Resting ? _text.Get("team.resting")
					: worker.TrainingEndsAt > 0
					? mentor.Id == 0 ? _text.Get("trainingNow") : _text.Get("trainingWithMentor", mentor.Name)
					: worker.SupportDuty ? _text.Get("Support")
					: activity.Stage == OrderStage.Maintenance ? _text.Get("Maintenance")
					: activity.EmployeeId == 0
						? _text.Get("staffIdle")
						: _text.Get(
							"staffTask",
							Client(active.First(order => order.Id == activity.OrderId)),
							_text.Get(activity.Stage.ToString())
						);
				string tone = worker.Resting ? "idle" : worker.TrainingEndsAt > 0 ? "train" :
					worker.SupportDuty || activity.EmployeeId != 0 ? "busy" : "idle";
				card.Add(StatusLine(work, tone));
				if (_state.HasWellbeingRules)
				{
					card.Add(Detail(_text.Get("team.wellbeing", worker.Motivation, worker.Fatigue), "card-sub"));
				}
				if (_dismiss == worker.Id)
				{
					card.Add(OfficeUi.Callout(_text.Get("dismissConfirmation", worker.Salary), "warning", "warn"));
				}

				List<string> choices = new() { _text.Get("autoAssign") };
				CompanyOrderSnapshot[] assignable = worker.Role == EmployeeRole.SupportSpecialist
					? Array.Empty<CompanyOrderSnapshot>()
					: active;
				choices.AddRange(assignable.Select(Client));
				int selected = Array.FindIndex(assignable, order => order.Id == worker.OrderId) + 1;
				if (worker.CanSupport)
				{
					choices.Add(_text.Get("Support"));
					if (worker.SupportDuty)
					{
						selected = choices.Count - 1;
					}
				}

				DropdownField assignment = new(choices, selected) { name = "assign-" + worker.Id };
				assignment.AddToClassList("team-drop");
				assignment.RegisterValueChangedCallback(change =>
					{
						int index = choices.IndexOf(change.newValue);
						if (index > assignable.Length)
						{
							_commit(new SetSupportDutyCommand(worker.Id, true));
						}
						else if (index >= 0)
						{
							_commit(new AssignEmployeeCommand(worker.Id, index == 0 ? 0 : assignable[index - 1].Id));
						}
					}
				);
				card.Add(assignment);
				CompanyFurnitureSnapshot[] availableDesks = _state.Furniture.Where(item =>
					OfficeGrid.IsWorkplace(item.Kind) &&
					!_state.Employees.Any(other => other.Id != worker.Id && other.DeskId == item.Id)
				).ToArray();
				bool hasInstalledDesk = availableDesks.Any(item => item.Id == worker.DeskId);
				List<string> seats = availableDesks
					.Select(item => _text.Get("staffDesk", item.Id, item.X + 1, item.Z + 1)).ToList();
				if (!hasInstalledDesk)
				{
					seats.Insert(0, _text.Get("noDesk"));
				}

				DropdownField desk = new(seats, hasInstalledDesk
					? Array.FindIndex(availableDesks, item => item.Id == worker.DeskId)
					: 0)
				{
					name = "desk-" + worker.Id
				};
				desk.AddToClassList("team-drop");
				desk.SetEnabled(seats.Count > (hasInstalledDesk ? 1 : 0));
				desk.RegisterValueChangedCallback(change =>
					{
						int index = seats.IndexOf(change.newValue);
						int firstDeskIndex = hasInstalledDesk ? 0 : 1;
						if (index >= firstDeskIndex)
						{
							_commit(new ChangeEmployeeDeskCommand(worker.Id, availableDesks[index - firstDeskIndex].Id));
						}
					}
				);
				if (!hasInstalledDesk)
				{
					card.Add(OfficeUi.Callout(_text.Get("noDesk"), "warning", "warn"));
				}

				card.Add(desk);
				VisualElement actions = Actions(card);
				Button train = Action(
					"train-" + worker.Id,
					_text.Get("train", worker.TrainingPrice),
					() => _commit(new TrainEmployeeCommand(worker.Id))
				);
				train.SetEnabled(
					worker.TrainingEndsAt == 0 &&
					!worker.Resting &&
					worker.Skill < 5 &&
					!_state.Employees.Any(item => item.MentorId == worker.Id && item.TrainingEndsAt > _state.GameSeconds) &&
					_state.Cash >= worker.TrainingPrice
				);
				actions.Add(train);
				if (_state.HasWellbeingRules)
				{
					Button rest = Action(
						"rest-" + worker.Id,
						_text.Get(worker.Resting ? "team.resume" : "team.rest"),
						() => _commit(new SetEmployeeRestingCommand(worker.Id, !worker.Resting))
					);
					rest.SetEnabled(worker.TrainingEndsAt == 0 && (worker.Resting || worker.Fatigue > 0));
					actions.Add(rest);
				}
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
			{
				panel.Add(OfficeUi.Callout(_text.Get("needDesk"), "warning", "warn"));
			}

			foreach (CompanyCandidateSnapshot candidate in _state.Candidates.Where(item =>
					EmployeeCatalog.CanRecruit(item.Role, _state.Chapter)))
			{
				VisualElement card = StaffCard(panel, candidate.Name, candidate.AvatarId, candidate.Id,
					candidate.Role, candidate.Skill, candidate.Salary, candidate.Trait, "candidate-");
				VisualElement actions = Actions(card);
				Button hire = Action(
					"hire-" + candidate.Id,
					_text.Get("hire", candidate.Fee),
					() => _commit(new HireCandidateCommand(candidate.Id)),
					true
				);
				hire.SetEnabled(freeDesk && _state.Cash >= candidate.Fee);
				actions.Add(hire);
			}
		}

		private VisualElement StaffCard(
			VisualElement parent,
			string name,
			string avatarId,
			int instanceId,
			EmployeeRole role,
			int skill,
			int salary,
			CompanyTraitSnapshot trait,
			string prefix
		)
		{
			VisualElement card = Card(
				parent,
				name,
				prefix + instanceId,
				_text.Get("roleLevel", _text.Get(role.ToString()), skill),
				OfficeUi.Avatar(OfficeUi.Initials(name), OfficeUi.ColorOf(avatarId)),
				OfficeUi.Pips(skill, 5)
			);
			VisualElement chips = OfficeUi.Row("chips");
			chips.Add(OfficeUi.Chip(_text.Get("salaryChip", salary), "coin"));
			chips.Add(OfficeUi.Chip(_text.Get(trait.NameKey), "star", "violet"));
			card.Add(chips);
			string effect = TraitEffectText(trait);
			if (!string.IsNullOrEmpty(effect))
			{
				card.Add(Detail(effect, "card-sub"));
			}

			return card;
		}

		private string TraitEffectText(CompanyTraitSnapshot trait)
		{
			if (!trait.HasEffect)
			{
				return null;
			}

			string key = trait.EffectType switch
			{
				TraitEffectType.TrainingSpeed => "trait.effect.mentor",
				TraitEffectType.QaQuality => "trait.effect.perfectionist",
				TraitEffectType.DesignSpeed => "trait.effect.prototyper",
				TraitEffectType.QuietZoneSpeed => "trait.effect.quiet",
				TraitEffectType.MeetingSynergy => "trait.effect.social",
				TraitEffectType.CrossRoleSpeed => "trait.effect.adaptive",
				_ => null
			};
			if (key == null)
			{
				return null;
			}

			int amount = trait.AmountBasisPoints / 100;
			return trait.EffectType == TraitEffectType.TrainingSpeed
				? _text.Get(key, amount, trait.MentorCapacityCostBasisPoints / 100)
				: _text.Get(key, amount);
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

			CompanyFootprintSnapshot? footprint = ghost == null
				? null
				: _state.Footprint(ghost.Kind, ghost.X, ghost.Z, ghost.Rotation);
			_layout.ShowPlacement(ghost, footprint, issue, route);
			if (_draft != null)
			{
				DrawDraft(panel, ghost, issue, placement?.Effects, placement?.Revision ?? _state.Revision);
			}
			else
			{
				panel.Add(OfficeUi.Callout(_text.Get("buildHint"), "build", "info"));
			}

			if (_state.CanUndoFurniture)
			{
				Button undo = Action("undo-furniture", _text.Get("undoFurniture"), () => _commit(new UndoFurnitureCommand()));
				undo.AddToClassList("wide");
				panel.Add(undo);
			}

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

			DrawCatalog(panel);

			if (_state.StoredFurniture.Count > 0)
			{
				panel.Add(Detail(_text.Get("storageHeading"), "section"));
				foreach (CompanyFurnitureSnapshot stored in _state.StoredFurniture)
				{
					VisualElement card = Card(panel, _text.Get(stored.Kind.ToString()), "stored-furniture-" + stored.Id);
					Actions(card).Add(
						Action(
							"place-stored-" + stored.Id,
							_text.Get("placeFromStorage"),
							() =>
							{
								_draft = new FurnitureState
								{
									Id = stored.Id, Kind = stored.Kind, DefinitionId = stored.DefinitionId,
									X = -1, Z = -1, Rotation = stored.Rotation, PaidPrice = stored.PaidPrice
								};
								Draw();
							},
							true
						)
					);
				}
			}

			panel.Add(Detail(_text.Get("floorPlanHeading", _state.OfficeColumns, _state.OfficeDepth), "section"));
			VisualElement grid = new();
			grid.AddToClassList("grid");
			for (int z = _state.OfficeDepth - 1; z >= 0; z--)
			{
				VisualElement row = new();
				row.AddToClassList("grid-row");
				for (int x = 0; x < _state.OfficeColumns; x++)
				{
					Button cell = GridCell(x, z, footprint, issue);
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
				bool resourceInUse = IsActiveResource(existing);
				bool confirmingSale = _confirmSell == existing.Id;
				bool confirmingStore = _confirmStore == existing.Id;
				if (confirmingSale)
				{
					card.Add(OfficeUi.Callout(
						_text.Get("confirmSellWarning", _state.FurnitureSaleValue(existing.PaidPrice)),
						"warning",
						"bad"
					));
				}

				if (resourceInUse && (confirmingSale || confirmingStore))
				{
					card.Add(OfficeUi.Callout(
						_text.Get("activeFurnitureWarning", _state.Orders.Count(order => order.Stage == OrderStage.Verification)),
						"warning",
						"warn"
					));
				}

				actions.Add(
					Action(
						"move-" + existing.Id,
						_text.Get("move"),
						() =>
						{
							_confirmSell = 0;
							_confirmStore = 0;
							_draft = new FurnitureState
							{
								Id = existing.Id, Kind = existing.Kind, DefinitionId = existing.DefinitionId, X = existing.X, Z = existing.Z,
								Rotation = existing.Rotation
							};
							Draw();
						},
						true
					)
				);
				Button sell = Action(
					"sell-" + existing.Id,
					_text.Get(confirmingSale ? "confirmSell" : "sell", _state.FurnitureSaleValue(existing.PaidPrice)),
					() =>
					{
						if (!confirmingSale)
						{
							_confirmSell = existing.Id;
							_confirmStore = 0;
							_renderKey = null;
							Draw();
							return;
						}

						_confirmSell = 0;
						_selected = 0;
						_commit(new SellFurnitureCommand(existing.Id, confirmed: true));
					}
				);
				sell.AddToClassList("rd-button--destructive");
				sell.SetEnabled(!_state.Employees.Any(worker => worker.DeskId == existing.Id));
				actions.Add(sell);
				if (confirmingSale)
				{
					actions.Add(Action("cancel-sell-" + existing.Id, _text.Get("cancel"), () =>
					{
						_confirmSell = 0;
						_renderKey = null;
						Draw();
					}));
				}

				bool confirmingStoreNow = resourceInUse && confirmingStore;
				Button store = Action(
					"store-" + existing.Id,
					_text.Get(confirmingStoreNow ? "confirmStore" : "storeFurniture"),
					() =>
					{
						if (resourceInUse && !confirmingStoreNow)
						{
							_confirmStore = existing.Id;
							_confirmSell = 0;
							_renderKey = null;
							Draw();
							return;
						}

						_confirmStore = 0;
						_commit(new StoreFurnitureCommand(existing.Id, confirmActiveResourceShutdown: resourceInUse));
					}
				);
				store.SetEnabled(!_state.Employees.Any(worker => worker.DeskId == existing.Id));
				actions.Add(store);
				if (confirmingStoreNow)
				{
					actions.Add(Action("cancel-store-" + existing.Id, _text.Get("cancel"), () =>
					{
						_confirmStore = 0;
						_renderKey = null;
						Draw();
					}));
				}
			}
		}

		private void DrawDraft(
			VisualElement panel,
			FurnitureState ghost,
			PlacementIssue issue,
			IReadOnlyList<CompanyLayoutEffectSnapshot> effects,
			long revision
		)
		{
			string tone = issue switch
			{
				PlacementIssue.Valid => "good",
				PlacementIssue.MissingItem => "info",
				PlacementIssue.Unaffordable or PlacementIssue.Locked => "warn",
				_ => "bad"
			};
			VisualElement mark = OfficeUi.FurnitureBadge(_draft.Kind, "furn-badge-large");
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
			{
				foreach (CompanyLayoutEffectSnapshot effect in effects)
				{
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
				}
			}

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
				() => ConfirmPlacement(ghost, revision),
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

		private Button GridCell(int x, int z, CompanyFootprintSnapshot? ghost, PlacementIssue issue)
		{
			CompanyFurnitureSnapshot occupied = _state.Furniture.FirstOrDefault(item => item.Covers(x, z));
			bool hasFurniture = occupied.Id != 0;
			bool entrance = (x, z) == (_state.OfficeEntrance.X, _state.OfficeEntrance.Z);
			Button button = new(() => ChooseCell(x, z)) { name = $"cell-{x}-{z}", text = entrance ? _text.Get("entry") : string.Empty };
			button.tooltip = !hasFurniture
				? _text.Get("gridCell", x + 1, z + 1)
				: _text.Get(occupied.Kind.ToString());
			button.AddToClassList("grid-cell");
			button.EnableInClassList("grid-occupied", hasFurniture);
			if (hasFurniture)
			{
				button.AddToClassList("cell-" + occupied.Kind);
				button.EnableInClassList("grid-selected", occupied.Id == _selected);
				if ((x, z) == (occupied.X, occupied.Z))
				{
					button.Add(OfficeUi.Icon(OfficeUi.FurnitureIcon(occupied.Kind), "cell-icon"));
				}
			}

			button.EnableInClassList("grid-entrance", entrance);
			if (ghost.HasValue && ghost.Value.Covers(x, z))
			{
				button.AddToClassList(issue == PlacementIssue.Valid ? "grid-valid" : "grid-invalid");
			}
			if (ghost?.Approach is GridCell approach && (approach.X, approach.Z) == (x, z))
			{
				button.AddToClassList("grid-approach");
			}
			return button;
		}

		private void DrawCatalog(VisualElement panel)
		{
			FurnitureCategory[] categories = _state.Catalog
				.Where(item => item.Category.HasValue)
				.Select(item => item.Category.Value)
				.Distinct()
				.OrderBy(category => category)
				.ToArray();
			if (_buildCategory.HasValue && !categories.Contains(_buildCategory.Value))
			{
				_buildCategory = null;
			}

			panel.Add(Detail(_text.Get("catalogHeading"), "section"));
			if (categories.Length > 1)
			{
				VisualElement filters = OfficeUi.Row("catalog-filters");
				filters.Add(CategoryFilter(null, _state.Catalog.Count));
				foreach (FurnitureCategory category in categories)
					filters.Add(CategoryFilter(category, _state.Catalog.Count(item => item.Category == category)));

				panel.Add(filters);
			}

			VisualElement catalogue = new();
			catalogue.AddToClassList("tile-grid");
			panel.Add(catalogue);
			IEnumerable<CompanyCatalogItemSnapshot> shown = _state.Catalog
				.Where(item => !_buildCategory.HasValue || item.Category == _buildCategory)
				.OrderBy(item => item.Unlocked ? 0 : 1);
			foreach (CompanyCatalogItemSnapshot item in shown)
				catalogue.Add(CatalogCard(item));
		}

		private Button CategoryFilter(FurnitureCategory? category, int count)
		{
			string id = category?.ToString() ?? "all";
			Button filter = new(() =>
				{
					_buildCategory = category;
					Draw();
				}
			) { name = "build-filter-" + id, text = _text.Get("category-" + id, count) };
			filter.AddToClassList("catalog-filter");
			filter.EnableInClassList("catalog-filter-selected", _buildCategory == category);
			return filter;
		}

		private Button CatalogCard(CompanyCatalogItemSnapshot item)
		{
			FurnitureKind chosen = item.Kind;
			Button tile = new(() =>
				{
					_draft = new FurnitureState { Kind = chosen, X = -1, Z = -1 };
					_selected = 0;
					_confirmSell = 0;
					_confirmStore = 0;
					Draw();
				}
			) { name = "build-" + item.Kind };
			tile.AddToClassList("tile");
			tile.AddToClassList("tile-" + item.Kind);
			tile.EnableInClassList("tile-selected", _draft?.Kind == item.Kind && _draft.Id == 0);
			tile.EnableInClassList("tile-locked", !item.Unlocked);
			tile.SetEnabled(item.Unlocked);

			VisualElement head = OfficeUi.Row("tile-head");
			head.Add(OfficeUi.FurnitureBadge(item.Kind));
			VisualElement title = OfficeUi.Row("tile-title");
			title.Add(OfficeUi.Text(_text.Get(item.Kind.ToString()), "tile-name"));
			bool affordable = _state.Cash >= item.Price;
			Label price = OfficeUi.Text(_text.Get("priceChip", item.Price), "tile-price");
			price.EnableInClassList("tile-price-short", item.Unlocked && !affordable);
			title.Add(price);
			head.Add(title);
			tile.Add(head);

			VisualElement stats = OfficeUi.Row("tile-stats");
			stats.Add(Footprint(item.Width, item.Depth));
			AddResource(stats, item.DeskSlots, "resDesk", "person");
			AddResource(stats, item.QaSlots, "resQa", "check-circle");
			AddResource(stats, item.TrainingSlots, "resTraining", "flask");
			AddResource(stats, item.SupportSlots, "resSupport", "headset");
			AddResource(stats, item.ComputeCapacity, "resCompute", "platform");
			AddResource(stats, item.ChargeSlots, "resCharge", "bolt");
			AddResource(stats, item.PowerDraw, "resPower", "bolt", "power");
			tile.Add(stats);

			foreach (CompanyCatalogEffectSnapshot effect in item.Effects)
			{
				tile.Add(OfficeUi.Chip(
					_text.Get("effect-" + effect.Kind, effect.AmountBasisPoints / 100, effect.RadiusCells),
					"star",
					"violet"
				));
			}

			if (!item.Unlocked)
			{
				tile.Add(OfficeUi.Chip(
					item.LockDistrict.HasValue
						? _text.Get("lockedDistrict", _text.Get("chapter-" + (CampaignChapter)(int)item.LockDistrict.Value))
						: _text.Get("lockedEra", _text.Get("era-" + item.UnlockEraId)),
					"lock",
					"locked"
				));
			}
			else if (!affordable)
			{
				tile.Add(OfficeUi.Chip(_text.Get("needCash", item.Price - _state.Cash), "coin", "warn"));
			}

			tile.tooltip = _text.Get(item.Kind + "-hint");
			return tile;
		}

		private VisualElement Footprint(int width, int depth)
		{
			VisualElement footprint = OfficeUi.Row("footprint");
			footprint.pickingMode = PickingMode.Ignore;
			VisualElement cells = new() { pickingMode = PickingMode.Ignore };
			cells.AddToClassList("footprint-cells");
			for (int z = 0; z < depth; z++)
			{
				VisualElement row = OfficeUi.Row("footprint-row");
				row.pickingMode = PickingMode.Ignore;
				for (int x = 0; x < width; x++)
				{
					VisualElement cell = new() { pickingMode = PickingMode.Ignore };
					cell.AddToClassList("footprint-cell");
					row.Add(cell);
				}

				cells.Add(row);
			}

			footprint.Add(cells);
			footprint.Add(OfficeUi.Text(_text.Get("footprintSize", width, depth), "footprint-text"));
			return footprint;
		}

		private void AddResource(VisualElement stats, int amount, string key, string icon, string tone = "info")
		{
			if (amount > 0)
			{
				stats.Add(OfficeUi.Chip(_text.Get(key, amount), icon, tone));
			}
		}

		public void ChooseCell(int x, int z)
		{
			if (_tab != "build" ||
				_state == null ||
				x < 0 ||
				x >= _state.OfficeColumns ||
				z < 0 ||
				z >= _state.OfficeDepth ||
				!_root.Q("deskPanel").enabledInHierarchy)
			{
				return;
			}

			if (_draft == null)
			{
				_confirmSell = 0;
				_confirmStore = 0;
				_selected = _state.Furniture.FirstOrDefault(item => item.Covers(x, z)).Id;
			}
			else
			{
				(_draft.X, _draft.Z) = (x, z);
			}

			Draw();
		}

		private void ConfirmPlacement(FurnitureState item, long revision)
		{
			_draft = null;
			_selected = 0;
			Draw();
			if (item.Id == 0)
			{
				_commit(new BuildFurnitureCommand(item.Kind, item.X, item.Z, item.Rotation, revision));
			}
			else if (_state.StoredFurniture.Any(stored => stored.Id == item.Id))
			{
				_commit(new PlaceStoredFurnitureCommand(item.Id, item.X, item.Z, item.Rotation, revision));
			}
			else
			{
				_commit(new MoveFurnitureCommand(item.Id, item.X, item.Z, item.Rotation, revision));
			}
		}

		private void DrawVersions(VisualElement panel)
		{
			if (_state.Modules.Count == 0)
			{
				panel.Add(OfficeUi.EmptyState(_text.Get("platformLocked"), "platform"));
			}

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
				{
					card.Add(Detail(_text.Get("noModuleClients"), "card-sub"));
				}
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

		private bool IsActiveResource(CompanyFurnitureSnapshot item) => item.Kind == FurnitureKind.QaStand &&
			_state.Furniture.Count(value => value.Kind == FurnitureKind.QaStand) == 1 &&
			_state.Orders.Any(order => order.Active && order.Stage == OrderStage.Verification);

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
			{
				card.AddToClassList(accent);
			}

			VisualElement head = OfficeUi.Row("card-head");
			if (lead != null)
			{
				head.Add(lead);
			}

			VisualElement titles = new();
			titles.AddToClassList("card-titles");
			titles.Add(Detail(title, "card-title"));
			if (subtitle != null)
			{
				titles.Add(Detail(subtitle, "card-sub"));
			}

			head.Add(titles);
			if (trailing != null)
			{
				head.Add(trailing);
			}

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