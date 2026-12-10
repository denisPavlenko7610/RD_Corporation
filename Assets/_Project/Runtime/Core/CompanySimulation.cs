using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed partial class CompanySimulation
	{
		public const int Schema = 6;
		public const int PeriodSeconds = 600;
		public const int OfflineLimitSeconds = 8 * 3600;
		public const int QaStandPrice = 450;
		private const int LedgerLimit = 256;
		private static readonly AdvancePhase[] AdvancePipeline =
		{
			AdvancePhase.Completion,
			AdvancePhase.Release,
			AdvancePhase.RevenueAndSupport,
			AdvancePhase.Expenses,
			AdvancePhase.MarketAndEvents
		};
		private readonly CompanyState _state;

		public CompanySimulation(CompanyState state)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
		}

		public CommandResult ExecuteCommand(CompanyCommand command)
		{
			if (command == null)
				throw new ArgumentNullException(nameof(command));

			return command.Execute(this, _state);
		}

		public static CompanyState Create(long utcSeconds, int seed)
		{
			CompanyState state = new()
			{
				Schema = Schema, UtcSeconds = utcSeconds, Seed = seed, NextOrderId = 1, Cash = 2500
			};
			CompanySimulation simulation = new(state);
			simulation.InitializeOffice(false);
			simulation.Offer(0);
			return state;
		}

		public bool BuyQaStand()
		{
			return !_state.HasQaStand && Build(FurnitureKind.QaStand, 7, 2, 0);
		}

		public bool Accept(int orderId, bool rush = false)
		{
			return Accept(orderId, rush, reuse: true);
		}

		public bool Accept(int orderId, bool rush, bool reuse)
		{
			OrderState order = Find(orderId);
			if (order == null || order.Stage != OrderStage.Offered || _state.Orders.Count(item => item.Active) >= 3)
				return false;

			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			if (order.TemplateId != OrderCatalog.RescueId && ((!order.LegacyOffer && !DistrictUnlocked(OrderCatalog.DistrictOf(order.TemplateId), _state.Chapter))
				|| ClientAlreadyWorking(order)))
				return false;

			RecipePreview recipe = PreviewRecipe(order.TemplateId, rush, reuse);
			if (rush &&
				(order.TemplateId == OrderCatalog.RescueId || recipe.ExpectedQuality < definition.QualityThreshold))
				return false;

			if (order.TemplateId == OrderCatalog.RescueId && !CanRescue())
				return false;

			order.Rush = rush;
			order.ReusedModules = recipe.Reused;
			order.RecipeDebt = recipe.Debt;
			foreach (Capability capability in Capabilities(recipe.Reused))
				order.Pins.Add(new ModulePin { Capability = capability, Version = LatestModule(capability).Version });
			order.DueAt = _state.GameSeconds + definition.DueSeconds;
			if (order.TemplateId == OrderCatalog.RescueId)
			{
				Start(order, OrderStage.Development);
				return true;
			}

			Start(order, OrderStage.Research);
			Receive(AdvancePayment(definition), CashReason.Advance, order.Id);
			RefillBoard();
			RefreshRescueOffer();
			return true;
		}

		public bool SetPriority(int orderId, int priority)
		{
			OrderState order = Find(orderId);
			if (order == null || !order.Active || priority < 0 || priority > 2)
				return false;

			order.Priority = priority;
			return true;
		}

		public bool Cancel(int orderId)
		{
			OrderState order = Find(orderId);
			if (order == null || !order.Active || order.TemplateId == OrderCatalog.RescueId)
				return false;

			int refund = AdvancePayment(OrderCatalog.Get(order.TemplateId));
			long paid = Math.Min(refund, _state.Cash);
			Spend(paid, CashReason.Refund, order.Id);
			_state.Debt += refund - paid;
			order.Stage = OrderStage.Cancelled;
			order.RemainingWork = 0;
			ClearAssignments(order.Id);
			RefillBoard();
			RefreshRescueOffer();
			return true;
		}

		public bool RetryVerification(int orderId)
		{
			OrderState order = Find(orderId);
			if (order == null || order.Stage != OrderStage.Rework)
				return false;

			order.Rush = false;
			Start(order, OrderStage.Verification);
			return true;
		}

		public AdvanceReport AdvanceTo(long utcSeconds, bool offline)
		{
			bool rollback = utcSeconds < _state.UtcSeconds;
			long elapsed = rollback ? 0 : utcSeconds - _state.UtcSeconds;
			long seconds = offline ? Math.Min(elapsed, OfflineLimitSeconds) : elapsed;
			AdvanceReport report = Advance(seconds);
			report.ClockRolledBack = rollback;
			report.SkippedSeconds = elapsed - seconds;
			_state.UtcSeconds = Math.Max(_state.UtcSeconds, utcSeconds);
			return report;
		}

		public AdvanceReport Advance(long seconds)
		{
			if (seconds < 0)
				throw new ArgumentOutOfRangeException(nameof(seconds));

			long end = checked(_state.GameSeconds + seconds);
			long receipts = _state.Receipts;
			long payments = _state.Payments;
			List<int> released = new();

			while (_state.GameSeconds < end)
			{
				RefreshEvents();
				List<WorkAssignment> assignments = Schedule();
				List<OperationWork> operations = ScheduleOperations(assignments);
				long now = _state.GameSeconds;
				long period = now + PeriodSeconds - now % PeriodSeconds;
				long next = Math.Min(end, period);
				if (_state.NextEventAt > now)
					next = Math.Min(next, _state.NextEventAt);
				if (_state.Notice != null)
					next = Math.Min(next, _state.Notice.ExpiresAt);
				foreach (OperationWork work in operations)
					next = Math.Min(next, now + (work.Remaining + work.Rate - 1) / work.Rate);

				foreach (EmployeeState worker in _state.Employees)
					if (worker.TrainingEndsAt > now)
						next = Math.Min(next, worker.TrainingEndsAt);

				foreach (OrderState order in _state.Orders)
					if (order.Active && !order.Late && order.DueAt > now)
						next = Math.Min(next, order.DueAt);

				foreach (WorkAssignment assignment in assignments)
					next = Math.Min(
						next,
						now + (assignment.Order.RemainingWork + assignment.Rate - 1) / assignment.Rate
					);

				_state.GameSeconds = next;
				RunAdvancePipeline(assignments, operations, now, next, period, released);
				RefreshRescueOffer();
			}

			List<WorkAssignment> remaining = Schedule();
			List<OperationWork> remainingOperations = ScheduleOperations(remaining);
			return new AdvanceReport
			{
				Seconds = seconds,
				Income = _state.Receipts - receipts,
				Spending = _state.Payments - payments,
				Released = released,
				FreeWorkers = _state.Employees.Count(item => item.TrainingEndsAt == 0) -
					remaining.Count(item => item.EmployeeId != 0) - remainingOperations.Count,
				WaitingSupport = Clients().Count(item => item.SupportBacklog > 0),
				RunningOperations = remainingOperations.Where(item => item.Job != null).Select(item => item.Job.Id).ToArray(),
				Workers = remaining.Where(item => item.EmployeeId != 0)
					.Select(item => new WorkerActivity(item.EmployeeId, item.Order.Id, item.Order.Stage))
					.Concat(remainingOperations.Select(item => new WorkerActivity(item.Employee, item.Client?.Id ?? item.Job.ClientId,
						item.Client != null ? OrderStage.Support : OrderStage.Maintenance))).ToArray(),
				Blocked = _state.Orders.Where(order => order.Active)
					.Select(order => new OrderBlock(order.Id, GetBlock(order, remaining))).ToArray()
			};
		}

		private List<WorkAssignment> Schedule()
		{
			List<WorkAssignment> assignments = new();
			HashSet<int> occupiedWorkers = new();
			List<FurnitureState> stands = _state.Furniture.Where(item => item.Kind == FurnitureKind.QaStand).ToList();
			foreach (OrderState order in _state.Orders.Where(order => order.Active)
				.OrderByDescending(order => order.Priority).ThenBy(order => order.Id))
			{
				if (order.Stage == OrderStage.Rework || (order.Stage == OrderStage.Verification && stands.Count == 0))
					continue;

				EmployeeState worker = EligibleWorkers(order)
					.Where(item => !occupiedWorkers.Contains(item.Id))
					.OrderByDescending(item => item.OrderId == order.Id)
					.ThenByDescending(item => Rate(item, order.Stage, null)).ThenBy(item => item.Id).FirstOrDefault();
				if (worker == null && order.TemplateId == OrderCatalog.RescueId)
					assignments.Add(new WorkAssignment(order, 1000, 0));
				if (worker == null)
					continue;

				FurnitureState stand = order.Stage == OrderStage.Verification
					? stands.OrderByDescending(item => Rate(worker, order.Stage, item)).ThenBy(item => item.Id).First()
					: null;
				if (stand != null)
					stands.Remove(stand);

				assignments.Add(new WorkAssignment(order, Rate(worker, order.Stage, stand), worker.Id));
				occupiedWorkers.Add(worker.Id);
			}

			return assignments;
		}

		private BlockReason GetBlock(OrderState order, List<WorkAssignment> active)
		{
			if (order.Stage == OrderStage.Rework)
				return BlockReason.Rework;

			if (order.Stage == OrderStage.Verification && !_state.HasQaStand)
				return BlockReason.QaStand;

			if (active.Any(assignment => assignment.Order == order))
				return BlockReason.None;

			return EligibleWorkers(order).Any() ? BlockReason.Queue : BlockReason.NoWorker;
		}

		private void RunAdvancePipeline(
			List<WorkAssignment> assignments,
			List<OperationWork> operations,
			long now,
			long next,
			long period,
			List<int> released
		)
		{
			List<OrderState> completedOrders = new();
			int recurringIncome = 0;

			foreach (AdvancePhase phase in AdvancePipeline)
			{
				switch (phase)
				{
					case AdvancePhase.Completion:
						foreach (OperationWork work in operations)
							work.Advance(next - now);

						foreach (WorkAssignment assignment in assignments)
							assignment.Order.RemainingWork = (int)Math.Max(
								0,
								assignment.Order.RemainingWork - (next - now) * assignment.Rate
							);

						foreach (WorkAssignment assignment in assignments.OrderBy(item => item.Order.Id))
							if (assignment.Order.RemainingWork == 0)
							{
								if (assignment.Order.Stage == OrderStage.Verification && assignment.EmployeeId != 0)
									assignment.Order.QualitySpecialist = EmployeeCatalog.Get(
										_state.Employees.Find(worker => worker.Id == assignment.EmployeeId).DefinitionId
									).Trait == EmployeeTrait.Quality;

								if (CompleteStage(assignment.Order))
									completedOrders.Add(assignment.Order);
							}

						break;
					case AdvancePhase.Release:
						foreach (OrderState order in completedOrders)
							ReleaseOrder(order, released);

						foreach (OrderState order in _state.Orders)
							if (order.Active && order.DueAt <= next)
								order.Late = true;

						foreach (EmployeeState worker in _state.Employees)
							if (worker.TrainingEndsAt != 0 && worker.TrainingEndsAt == next)
							{
								worker.Skill = EmployeeCatalog.SkillOf(worker) + 1;
								worker.TrainingEndsAt = 0;
							}

						foreach (OperationWork work in operations.Where(item => item.Job != null && item.Job.Remaining == 0 &&
							_state.Operations.Contains(item.Job)).OrderBy(item => item.Job.Id))
							FinishOperation(work.Job);

						break;
					case AdvancePhase.RevenueAndSupport:
						if (next == period)
							recurringIncome = SettleRevenueAndSupport();

						break;
					case AdvancePhase.Expenses:
						if (next == period)
							SettleExpenses(recurringIncome);

						break;
					case AdvancePhase.MarketAndEvents:
						RefreshEvents();
						break;
					default:
						throw new ArgumentOutOfRangeException(nameof(phase));
				}
			}
		}

		private bool CompleteStage(OrderState order)
		{
			if (order.Stage == OrderStage.Research)
			{
				Start(order, OrderStage.Development);
				return false;
			}

			bool rescue = order.TemplateId == OrderCatalog.RescueId;
			if (order.Stage == OrderStage.Development && !rescue)
			{
				Start(order, OrderStage.Verification);
				return false;
			}

			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			order.Quality = rescue ? 100 : Quality(definition, order.Rush, order.RecipeDebt);
			if (order.Quality < definition.QualityThreshold)
			{
				order.Stage = OrderStage.Rework;
				return false;
			}

			return true;
		}

		private void ReleaseOrder(OrderState order, List<int> released)
		{
			bool rescue = order.TemplateId == OrderCatalog.RescueId;
			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			order.Stage = OrderStage.Released;
			ClearAssignments(order.Id);
			PublishModules(order);
			ReplaceSubscription(order);
			int payout = definition.Price - (rescue ? 0 : AdvancePayment(definition));
			if (order.Late && !rescue)
				payout -= payout / 5;
			else
				_state.Reputation += definition.Reputation;

			Receive(payout, CashReason.Release, order.Id);
			if (!order.Late)
				Receive(order.DeadlineBonus, CashReason.EventReward, order.Id);
			released.Add(order.Id);
			UpdateCampaign();
			RefillBoard();
		}

		private int SettleRevenueAndSupport()
		{
			int recurringIncome = 0;
			foreach (OrderState order in Clients())
			{
				if (!SubscriptionPaused(order))
				{
					int payment = OrderCatalog.Get(order.TemplateId).Subscription;
					recurringIncome += payment;
					Receive(payment, CashReason.Subscription, order.Id);
				}

				int demand = SupportDemand(order) * SupportUnit;
				order.SupportBacklog = Math.Min(order.SupportBacklog + demand, 6 * demand);
			}

			return recurringIncome;
		}

		private void SettleExpenses(int recurringIncome)
		{
			int payroll = _state.Employees.Sum(item => EmployeeCatalog.Get(item.DefinitionId).Salary);
			Charge(payroll, CashReason.Payroll);
			Charge(50, CashReason.Rent);
			_state.LastOperatingProfit = recurringIncome - payroll - 50;
			_state.PositivePeriods = _state.LastOperatingProfit > 0 ? Math.Min(2, _state.PositivePeriods + 1) : 0;
			UpdateCampaign();
		}

		private void Charge(int amount, CashReason reason)
		{
			long paid = Math.Min(amount, _state.Cash);
			Spend(paid, reason);
			_state.Debt += amount - paid;
		}

		private void Receive(int amount, CashReason reason, int orderId)
		{
			if (amount == 0)
				return;

			_state.Cash += amount;
			_state.Receipts += amount;
			Record(amount, reason, orderId);
			Spend(Math.Min(amount / 4, _state.Debt), CashReason.DebtPayment);
		}

		private void Spend(long amount, CashReason reason, int orderId = 0)
		{
			if (amount == 0)
				return;

			_state.Cash -= amount;
			_state.Payments += amount;
			if (reason == CashReason.DebtPayment)
				_state.Debt -= amount;

			Record(-amount, reason, orderId);
		}

		private void Record(long amount, CashReason reason, int orderId)
		{
			_state.Ledger.Add(
				new LedgerEntry { At = _state.GameSeconds, Amount = amount, Reason = reason, OrderId = orderId }
			);
			if (_state.Ledger.Count > LedgerLimit)
				_state.Ledger.RemoveAt(0);
		}

		private void RefillBoard()
		{
			while (_state.Orders.Count(order =>
					order.Stage == OrderStage.Offered && order.TemplateId != OrderCatalog.RescueId && OfferVisible(order, _state.SelectedDistrict)
				) <
				3)
			{
				List<int> candidates = OrderCatalog.Contracts.Where(AvailableContract).ToList();
				if (candidates.Count == 0 && !_state.Orders.Any(order => order.Stage == OrderStage.Offered &&
					order.TemplateId != OrderCatalog.RescueId && OfferVisible(order, _state.SelectedDistrict)))
					candidates.AddRange(RecoveryContracts());
				if (candidates.Count == 0)
					break;

				int candidateIndex = SeededRandom.NextInt(_state, RandomStream.Market, candidates.Count);
				Offer(candidates[candidateIndex]);
			}
		}

		private bool CanRescue()
		{
			return !_state.Orders.Any(order => order.Active) &&
				(_state.Cash == 0 || (!_state.HasQaStand && _state.Cash < QaStandPrice && _state.Debt > 0));
		}

		private void RefreshRescueOffer()
		{
			bool available = CanRescue();
			OrderState offer = _state.Orders.Find(order =>
				order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered
			);
			if (available && offer == null)
				Offer(OrderCatalog.RescueId);
			else if (!available && offer != null)
				_state.Orders.Remove(offer);
		}

		private void Offer(int templateId)
		{
			_state.Orders.Add(new OrderState { Id = _state.NextOrderId++, TemplateId = templateId });
		}

		private OrderState Find(int id) => _state.Orders.Find(order => order.Id == id);
		private static int AdvancePayment(OrderDefinition definition) => definition.Price / 4;

		private void Start(OrderState order, OrderStage stage)
		{
			order.Stage = stage;
			order.RemainingWork = OrderCatalog.Get(order.TemplateId).Work(stage, order.Rush);
			if (stage == OrderStage.Development)
				order.RemainingWork -= OrderCatalog.WorkSaved(order.TemplateId, order.ReusedModules);
		}

		private enum AdvancePhase
		{
			Completion,
			Release,
			RevenueAndSupport,
			Expenses,
			MarketAndEvents
		}

		private readonly struct WorkAssignment
		{
			public readonly OrderState Order;
			public readonly int Rate;
			public readonly int EmployeeId;

			public WorkAssignment(OrderState order, int rate, int employeeId)
			{
				Order = order;
				Rate = rate;
				EmployeeId = employeeId;
			}
		}
	}
}