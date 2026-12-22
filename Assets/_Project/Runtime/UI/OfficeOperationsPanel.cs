using System;
using System.Linq;
using UnityEngine.UIElements;

namespace RD.Corporation
{
	internal sealed partial class OfficePanels
	{
		private bool _confirmCloseCompany;
		private bool _confirmDeclineRescue;
		public void RefreshLanguage()
		{
			foreach (string tab in _tabs)
				_root.Q<Button>("tab-" + tab).text = _text.Get("tab-" + tab);

			_root.Q<Label>("panelTitle").text = _text.Get(_tab == "orders" ? "board" : "tab-" + _tab);
			_renderKey = null;
			if (_state != null && _tab != "orders")
			{
				Render(_state, _report);
			}
		}

		public void OpenOperations() => SelectTab("operations");

		private static string OperationsKey(CompanyQuerySnapshot state) =>
			$"{state.Notice?.Kind}:{state.Notice?.OrderId}:{state.Cash}:{state.Expanded}|" +
			$"{state.GameSeconds / CompanySimulation.SecondsPerWeek}:{state.RestructuringEndsAt}:{state.CanDeclineRescue}:{state.IsBankrupt}|" +
			string.Join(",", state.Operations.Select(job => $"{job.Id}:{job.InQa}:{job.Remaining / 6000}")) + "|" +
			string.Join(",", state.Orders.Where(order => order.Stage == OrderStage.Released).Select(order =>
				$"{order.Id}:{order.SupportBacklog / 600}:{string.Join(".", order.Pins.Select(pin => pin.Version))}")) + "|" +
			string.Join(",", state.Employees.Select(worker => $"{worker.Id}:{worker.SupportDuty}")) + "|" + state.Furniture.Count;

		private void DrawVersionActions(VisualElement card, CompanyModuleSnapshot module)
		{
			if (module.LatestVersion == module.Version)
			{
				bool pending = _state.Operations.Any(job => job.Capability == module.Capability && job.ClientId == 0);
				if (pending)
				{
					card.Add(OfficeUi.Callout(_text.Get("stabilizing"), "recycle", "info"));
				}
				else if (module.Debt > 0)
				{
					Button stabilize = Action("stabilize-" + module.Capability, _text.Get("stabilize", module.Version + 1,
						Math.Max(0, module.Debt - 20)), () => _commit(new StabilizeModuleCommand(module.Capability)), true);
					VisualElement actions = Actions(card);
					actions.Add(stabilize);
				}

				return;
			}

			foreach (CompanyOrderSnapshot client in _state.Orders.Where(order => order.Stage == OrderStage.Released &&
				order.Pins.Any(pin => pin.Capability == module.Capability && pin.Version == module.Version)))
			{
				bool pending = _state.Operations.Any(job => job.ClientId == client.Id && job.Capability == module.Capability);
				if (pending)
				{
					card.Add(OfficeUi.Callout(_text.Get("migrationPending", Client(client)), "recycle", "info"));
					continue;
				}

				int demand = client.SupportDemand;
				int projected = client.SupportDemandAfterMigration(module.Capability);
				VisualElement actions = Actions(card);
				actions.Add(Action($"migrate-{client.Id}-{module.Capability}", _text.Get("migrate", Client(client), module.LatestVersion),
					() => _commit(new MigrateClientCommand(client.Id, module.Capability))));
				card.Add(Detail(_text.Get("migrationDemand", demand, projected), "card-sub"));
			}
		}

		private void DrawOperations(VisualElement panel)
		{
			DrawCompanyStatus(panel);

			panel.Add(Detail(_text.Get("officeEvents"), "section"));
			if (_state.Notice != null)
			{
				CompanyEventSnapshot notice = _state.Notice;
				CompanyOrderSnapshot target = _state.Orders.FirstOrDefault(order => order.Id == notice.OrderId);
				VisualElement card = Card(
					panel,
					_text.Get("event-" + notice.Kind),
					"office-event",
					lead: OfficeUi.IconAvatar("mail", true),
					accent: "card-accent"
				);
				card.Add(Detail(_text.Get("event-body-" + notice.Kind, target.Id == 0 ? "" : Client(target),
					_text.Get(notice.Capability == Capability.None ? "genericModule" : notice.Capability.ToString()))));
				VisualElement chips = OfficeUi.Row("chips");
				chips.Add(OfficeUi.Chip(_text.Get("respondBy", notice.ExpiresAt / 60, notice.ExpiresAt % 60), "clock", "warn"));
				card.Add(chips);
				VisualElement actions = Actions(card);
				actions.Add(Action("accept-event", _text.Get("acceptEvent"), () => _commit(new ResolveOfficeEventCommand(true)), true));
				actions.Add(Action("decline-event", _text.Get("declineEvent"), () => _commit(new ResolveOfficeEventCommand(false))));
			}
			else
			{
				panel.Add(OfficeUi.EmptyState(_text.Get("noEvents"), "mail"));
			}

			panel.Add(Detail(_text.Get("supportQueue"), "section"));
			int stands = _state.Furniture.Count(item => item.Kind == FurnitureKind.SupportDesk);
			int workers = _state.Employees.Count(item => item.SupportDuty);
			bool ready = stands > 0 && workers > 0;
			panel.Add(OfficeUi.Callout(_text.Get("supportCapacity", workers, stands), "headset", ready ? "info" : "warn"));
			if (!ready)
			{
				VisualElement actions = Actions(panel);
				if (stands == 0)
				{
					actions.Add(Action("support-build", _text.Get("tab-build"), () => SelectTab("build")));
				}

				if (workers == 0)
				{
					actions.Add(Action("support-team", _text.Get("tab-team"), () => SelectTab("team")));
				}
			}

			CompanyOrderSnapshot[] clients = _state.Orders.Where(order => order.Stage == OrderStage.Released &&
				OrderCatalog.Get(order.TemplateId).Subscription > 0).ToArray();
			if (clients.Length == 0)
			{
				panel.Add(OfficeUi.EmptyState(_text.Get("noSupportClients"), "headset"));
			}

			foreach (CompanyOrderSnapshot client in clients)
			{
				string name = Client(client);
				bool paused = client.SubscriptionPaused;
				VisualElement card = Card(
					panel,
					name,
					"support-" + client.Id,
					lead: OfficeUi.Avatar(OfficeUi.Initials(name), OfficeUi.ColorOf(OrderCatalog.Get(client.TemplateId).ClientKey))
				);
				VisualElement status = OfficeUi.Row("chips");
				status.Add(
					OfficeUi.Chip(
						_text.Get(paused ? "supportPaused" : "supportPaid", OrderCatalog.Get(client.TemplateId).Subscription),
						paused ? "lock" : "check",
						paused ? "bad" : "good"
					)
				);
				card.Add(status);
				double limit = 2d * client.SupportDemand * CompanySimulation.SupportUnit;
				float load = limit > 0 ? (float)(client.SupportBacklog / limit) : 0f;
				card.Add(Detail(_text.Get("supportLoad", client.SupportBacklog / (double)CompanySimulation.SupportUnit,
					client.SupportDemand), "card-text"));
				card.Add(OfficeUi.Meter(load, paused ? "bad" : load >= 0.5f ? "warn" : "good", tall: true));
			}

			if (_state.Operations.Count > 0)
			{
				panel.Add(Detail(_text.Get("platformWork"), "section"));
			}

			foreach (CompanyOperationSnapshot job in _state.Operations.OrderBy(item => item.Id))
			{
				string title = job.ClientId == 0 ? _text.Get("stabilizing") : _text.Get("migrationPending",
					Client(_state.Orders.First(order => order.Id == job.ClientId)));
				VisualElement card = Card(panel, title, "operation-" + job.Id, lead: OfficeUi.IconAvatar("recycle"), accent: "card-accent-blue");
				card.Add(Detail(_text.Get("operationStage", _text.Get(job.Capability.ToString()), _text.Get(job.InQa ? "Verification" : "Development"),
					job.Remaining / (double)CompanySimulation.SupportUnit)));
				if (!_report.RunningOperations.Contains(job.Id))
				{
					card.Add(OfficeUi.Callout(_text.Get(job.InQa && !_state.HasQaStand ? "noQa" : "operationWaiting"), "warning", "warn"));
				}
			}
		}

		private void DrawCompanyStatus(VisualElement panel)
		{
			panel.Add(Detail(_text.Get("companyStatus"), "section"));
			if (_state.IsBankrupt)
			{
				panel.Add(OfficeUi.Callout(_text.Get("companyClosed"), "warning", "bad"));
				return;
			}

			if (_state.RestructuringEndsAt > 0)
			{
				long remainingSeconds = Math.Max(0, _state.RestructuringEndsAt - _state.GameSeconds);
				int secondsPerWeek = SimulationTimeConfig.Load().SecondsPerWeek;
				int remainingWeeks = (int)Math.Ceiling(remainingSeconds / (double)secondsPerWeek);
				panel.Add(OfficeUi.Callout(_text.Get("restructuringRemaining", remainingWeeks), "clock",
					_state.CanDeclineRescue ? "warn" : "info"));
				if (_state.CanDeclineRescue)
				{
					if (_confirmDeclineRescue)
					{
						panel.Add(OfficeUi.Callout(_text.Get("declineRescueWarning"), "warning", "bad"));
						VisualElement actions = Actions(panel);
						actions.Add(Action("confirm-decline-rescue", _text.Get("confirmDeclineRescue"), () =>
						{
							_confirmDeclineRescue = false;
							_commit(new DeclineRescueCommand());
						}, true));
						actions.Add(Action("cancel-decline-rescue", _text.Get("cancelCompanyClose"), () =>
						{
							_confirmDeclineRescue = false;
							_renderKey = null;
							Render(_state, _report);
						}));
					}
					else
					{
						VisualElement actions = Actions(panel);
						actions.Add(Action("decline-rescue", _text.Get("declineRescue"), () =>
						{
							_confirmDeclineRescue = true;
							_renderKey = null;
							Render(_state, _report);
						}));
					}
				}
			}

			if (_confirmCloseCompany)
			{
				panel.Add(OfficeUi.Callout(_text.Get("closeCompanyWarning"), "warning", "bad"));
				VisualElement actions = Actions(panel);
				actions.Add(Action("confirm-close-company", _text.Get("confirmCloseCompany"), () =>
				{
					_confirmCloseCompany = false;
					_commit(new CloseCompanyCommand());
				}, true));
				actions.Add(Action("cancel-close-company", _text.Get("cancelCompanyClose"), () =>
				{
					_confirmCloseCompany = false;
					_renderKey = null;
					Render(_state, _report);
				}));
			}
			else
			{
				VisualElement actions = Actions(panel);
				actions.Add(Action("close-company", _text.Get("closeCompany"), () =>
				{
					_confirmCloseCompany = true;
					_renderKey = null;
					Render(_state, _report);
				}));
			}
		}
	}
}
