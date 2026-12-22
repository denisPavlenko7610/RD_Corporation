using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed partial class CompanySimulation
	{
		public const int ExpansionPrice = 1800;
		public const int ExpansionReputation = 6;
		public const int SupportUnit = 6000;

		public bool Expand()
		{
			if (_state.Expanded || !FinanceSystem.CanSpend(_state.Finance, ExpansionCost) ||
				_state.Reputation < ExpansionReputationRequired)
			{
				return false;
			}

			Spend(ExpansionCost, CashReason.Expansion);
			_state.Expanded = true;
			UpdateCampaign();
			return true;
		}

		public bool SetSupportDuty(int employeeId, bool enabled)
		{
			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null || (enabled && !CanSupport(EmployeeCatalog.RoleOf(worker))))
			{
				return false;
			}

			worker.SupportDuty = enabled;
			if (enabled)
			{
				worker.OrderId = 0;
			}

			return true;
		}

		public bool SetEmployeeResting(int employeeId, bool resting)
		{
			if (!HasWellbeingRules)
			{
				return false;
			}

			EmployeeState worker = FindEmployee(employeeId);
			if (worker == null || worker.TrainingEndsAt != 0 || worker.Resting == resting ||
				(resting && worker.Fatigue <= 0))
			{
				return false;
			}

			worker.Resting = resting;
			return true;
		}

		public bool SetTeamCrunch(bool enabled)
		{
			if (enabled)
			{
				if (!CanStartTeamCrunch)
				{
					return false;
				}

				long duration;
				long endsAt;
				try
				{
					duration = checked((long)CrunchMaximumWeeks * EffectiveSecondsPerWeek);
					endsAt = checked(_state.GameSeconds + duration);
				}
				catch (OverflowException)
				{
					return false;
				}

				_state.CrunchEndsAt = endsAt;
				return true;
			}

			if (!IsCrunchActive)
			{
				return false;
			}

			_state.CrunchEndsAt = 0;
			return true;
		}

		private bool HasCrunchEligibleWorker() => _state.Employees.Any(worker =>
			worker.TrainingEndsAt == 0 && !worker.Resting && HasInstalledDesk(worker) &&
			(worker.SupportDuty || _state.Orders.Any(order => order.Id == worker.OrderId && order.Active))
		);

		public bool Stabilize(Capability capability)
		{
			ModuleState source = LatestModule(capability);
			if (source == null || (source.Debt == 0 && _state.Chapter < CampaignChapter.DistrictPlatform) || _state.Operations.Any(job => job.Capability == capability && job.ClientId == 0))
			{
				return false;
			}

			_state.Operations.Add(new OfficeOperation
			{
				Id = _state.NextOperationId++, Capability = capability, Version = source.Version, Remaining = 20 * SupportUnit
			});
			return true;
		}

		public bool MigrateClient(int orderId, Capability capability)
		{
			return QueueMigration(orderId, capability, 0);
		}

		public bool ResolveEvent(bool accept)
		{
			OfficeEvent notice = _state.Notice;
			if (notice == null || notice.ExpiresAt <= _state.GameSeconds)
			{
				return false;
			}

			if (accept)
			{
				switch (notice.Kind)
				{
					case OfficeEventKind.FirstRelease:
						Receive(120, CashReason.EventReward, notice.OrderId);
						break;
					case OfficeEventKind.Deadline:
						OrderState order = Find(notice.OrderId);
						if (order == null || !order.Active || order.DueAt <= _state.GameSeconds)
						{
							return false;
						}

						order.DeadlineBonus = 180;
						break;
					case OfficeEventKind.Pilot:
						if (!QueueMigration(notice.OrderId, notice.Capability, 240))
						{
							return false;
						}
						break;
					default:
						if (!ResolveDistrictEvent(notice))
						{
							return false;
						}
						break;
				}
			}

			CloseNotice();
			return true;
		}

		public ModuleState LatestModule(Capability capability) =>
			_state.Modules.Where(item => item.Capability == capability).OrderByDescending(item => item.Version).FirstOrDefault();

		public int SupportDemand(OrderState client)
		{
			return SupportDemandAfterMigration(client, Capability.None);
		}

		public int SupportDemandAfterMigration(OrderState client, Capability capability)
		{
			ModuleState target = capability == Capability.None ? null : LatestModule(capability);
			int localDebt = 5 + (client.Rush ? client.QualitySpecialist ? 10 : 15 : 0);
			double average = Capabilities(OrderCatalog.Requirements(client.TemplateId)).Select(feature =>
			{
				ModulePin pin = client.Pins.Find(item => item.Capability == feature);
				if (pin == null)
				{
					return (double)localDebt;
				}

				return feature == capability && target != null ? target.Debt : FindVersion(pin).Debt;
			}).DefaultIfEmpty(0).Average();
			return 4 + (int)Math.Ceiling(average / 10);
		}

		public bool SubscriptionPaused(OrderState client) => client.SupportBacklog > 2 * SupportDemand(client) * SupportUnit;

		private ModuleState FindVersion(ModulePin pin) =>
			_state.Modules.Find(item => item.Capability == pin.Capability && item.Version == pin.Version);

		private bool QueueMigration(int orderId, Capability capability, int reward)
		{
			OrderState client = Find(orderId);
			ModulePin pin = client?.Pins.Find(item => item.Capability == capability);
			ModuleState target = LatestModule(capability);
			if (client == null || !IsClient(client) || pin == null || target == null || pin.Version >= target.Version
				|| _state.Operations.Any(job => job.ClientId == orderId && job.Capability == capability))
			{
				return false;
			}

			_state.Operations.Add(new OfficeOperation
			{
				Id = _state.NextOperationId++, ClientId = orderId, Capability = capability, Version = target.Version,
				InQa = true, Remaining = 8 * SupportUnit, Reward = reward
			});
			return true;
		}

		private IEnumerable<OrderState> Clients() =>
			_state.Orders.Where(IsClient)
				.OrderBy(order => order.Id);

		private List<OperationWork> ScheduleOperations(List<WorkAssignment> orders)
		{
			List<OperationWork> work = new();
			if (_state.Operations.Count == 0 && !_state.Employees.Any(item => item.SupportDuty))
			{
				return work;
			}

			HashSet<int> busy = new(orders.Select(item => item.EmployeeId));
			int qa = QaCapacity(_state.Furniture)
				- orders.Count(item => item.Order.Stage == OrderStage.Verification);
			int stands = _state.Furniture.Count(item => OfficeGrid.SupportsClients(item.Kind));
			foreach (OrderState client in Clients().Where(item => item.SupportBacklog > 0)
				.OrderByDescending(SubscriptionPaused).ThenByDescending(item => item.SupportBacklog).ThenBy(item => item.Id))
			{
				if (stands == 0)
				{
					break;
				}

				EmployeeState worker = _state.Employees.Where(item => item.SupportDuty && item.TrainingEndsAt == 0 && !item.Resting
					&& HasInstalledDesk(item) && !busy.Contains(item.Id))
					.OrderByDescending(EmployeeCatalog.SkillOf).ThenBy(item => item.Id).FirstOrDefault();
				if (worker == null)
				{
					break;
				}

				work.Add(new OperationWork(null, client, worker.Id, SupportWorkRate(worker)));
				busy.Add(worker.Id);
				stands--;
			}

			foreach (OfficeOperation job in _state.Operations.OrderBy(item => item.Id))
			{
				if (job.InQa && qa == 0)
				{
					continue;
				}

				OrderStage stage = job.InQa ? OrderStage.Verification : OrderStage.Development;
				EmployeeState worker = _state.Employees.Where(item => !item.SupportDuty && item.OrderId == 0 && item.TrainingEndsAt == 0 && !item.Resting
					&& HasInstalledDesk(item) && !busy.Contains(item.Id) &&
					EmployeeCatalog.RolePercent(EmployeeCatalog.RoleOf(item), stage, _balance?.Content) > 0)
					.OrderByDescending(item => Rate(item, stage, null)).ThenBy(item => item.Id).FirstOrDefault();
				if (worker == null)
				{
					continue;
				}

				work.Add(new OperationWork(job, null, worker.Id, Rate(worker, stage, null)));
				busy.Add(worker.Id);
				if (job.InQa)
				{
					qa--;
				}
			}

			return work;
		}

		private void FinishOperation(OfficeOperation job)
		{
			if (!job.InQa)
			{
				job.InQa = true;
				job.Remaining = 8 * SupportUnit;
				return;
			}

			if (job.ClientId == 0)
			{
				ModuleState source = _state.Modules.Find(item => item.Capability == job.Capability && item.Version == job.Version);
				_state.Modules.Add(new ModuleState { Capability = job.Capability, Version = source.Version + 1, Debt = Math.Max(0, source.Debt - 20) });
			}
			else
			{
				OrderState client = Find(job.ClientId);
				client.Pins.Find(item => item.Capability == job.Capability).Version = job.Version;
				_state.CompletedMigrations++;
				UpdateCampaign();
				Receive(job.Reward, CashReason.EventReward, client.Id);
			}

			_state.Operations.Remove(job);
		}

		private void CloseNotice()
		{
			_state.Notice = null;
			_state.NextEventAt = _state.GameSeconds + 120;
		}

		private void RefreshEvents()
		{
			if (_state.Notice != null && (_state.Notice.ExpiresAt <= _state.GameSeconds ||
				(_state.Notice.Kind is OfficeEventKind.Deadline or OfficeEventKind.MarketDeadline) && Find(_state.Notice.OrderId)?.Active != true))
			{
				CloseNotice();
			}

			if (_state.Notice != null || _state.GameSeconds < _state.NextEventAt)
			{
				return;
			}

			OrderState client = Clients().FirstOrDefault();
			if (client != null && (_state.EventHistory & (int)OfficeEventKind.FirstRelease) == 0)
			{
				OpenNotice(OfficeEventKind.FirstRelease, client.Id, Capability.None);
				return;
			}

			if (client != null && (_state.EventHistory & (int)OfficeEventKind.Deadline) == 0)
			{
				OrderState order = _state.Orders.Where(item => item.Active && item.TemplateId != OrderCatalog.RescueId
					&& item.DueAt - _state.GameSeconds >= 60).OrderBy(item => item.DueAt).ThenBy(item => item.Id).FirstOrDefault();
				if (order != null)
				{
					OpenNotice(OfficeEventKind.Deadline, order.Id, Capability.None);
					_state.Notice.ExpiresAt = Math.Min(_state.Notice.ExpiresAt, order.DueAt);
					return;
				}
			}

			if ((_state.EventHistory & (int)OfficeEventKind.Pilot) == 0)
			{
				foreach (OrderState candidate in Clients())
				{
					foreach (ModulePin pin in candidate.Pins)
					{
						if (LatestModule(pin.Capability).Version > pin.Version
							&& !_state.Operations.Any(job => job.ClientId == candidate.Id && job.Capability == pin.Capability))
						{
							OpenNotice(OfficeEventKind.Pilot, candidate.Id, pin.Capability);
							return;
						}
					}
				}
			}

			RefreshDistrictEvents();
		}

		private void OpenNotice(OfficeEventKind kind, int orderId, Capability capability)
		{
			_state.EventHistory |= (int)kind;
			_state.Notice = new OfficeEvent { Kind = kind, OrderId = orderId, Capability = capability, ExpiresAt = _state.GameSeconds + 300 };
		}

		private readonly struct OperationWork
		{
			public readonly OfficeOperation Job;
			public readonly OrderState Client;
			public readonly int Employee;
			public readonly int Rate;
			public int Remaining => Job?.Remaining ?? Client.SupportBacklog;

			public OperationWork(OfficeOperation job, OrderState client, int employee, int rate)
			{
				Job = job;
				Client = client;
				Employee = employee;
				Rate = rate;
			}

			public void Advance(long elapsed)
			{
				int remaining = (int)Math.Max(0, Remaining - elapsed * Rate);
				if (Job != null)
				{
					Job.Remaining = remaining;
				}
				else
				{
					Client.SupportBacklog = remaining;
				}
			}
		}
	}
}
