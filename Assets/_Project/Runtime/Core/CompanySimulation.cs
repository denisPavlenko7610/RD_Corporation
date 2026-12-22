using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed class RescueRules
	{
		public static readonly RescueRules Disabled = new();

		private RescueRules()
		{
		}

		public RescueRules(
			int restructuringWeeks,
			int cashThreshold,
			int reward,
			int cooldownWeeks,
			int maximumPerCrisis,
			int secondsPerWeek
		)
		{
			if (restructuringWeeks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(restructuringWeeks));
			}
			if (cashThreshold < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(cashThreshold));
			}
			if (reward <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(reward));
			}
			if (cooldownWeeks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(cooldownWeeks));
			}
			if (maximumPerCrisis <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maximumPerCrisis));
			}
			if (secondsPerWeek <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(secondsPerWeek));
			}

			Enabled = true;
			CashThreshold = cashThreshold;
			Reward = reward;
			MaximumPerCrisis = maximumPerCrisis;
			RestructuringSeconds = checked((long)restructuringWeeks * secondsPerWeek);
			CooldownSeconds = checked((long)cooldownWeeks * secondsPerWeek);
		}

		public int CashThreshold { get; }
		public int Reward { get; }
		public int MaximumPerCrisis { get; }
		public long RestructuringSeconds { get; }
		public long CooldownSeconds { get; }
		public bool Enabled { get; }
	}

	public sealed partial class CompanySimulation
	{
		public const int FinanceSchema = 7;
		public const int EmployeeMarketSchema = 10;
		public const int WellbeingSchema = 12;
		public const int Schema = 14;
		public const int SecondsPerWeek = 20;
		public const int WeeksPerMonth = 4;
		public const int PeriodSeconds = SecondsPerWeek * WeeksPerMonth;
		public const int StartingCash = 6000;
		public const int MonthlyRent = 250;
		public const int OfflineLimitSeconds = 8 * 3600;
		public const int QaStandPrice = 450;
		private static readonly AdvancePhase[] AdvancePipeline =
		{
			AdvancePhase.Completion,
			AdvancePhase.Release,
			AdvancePhase.RevenueAndSupport,
			AdvancePhase.Expenses,
			AdvancePhase.MarketAndEvents
		};
		private readonly CompanyState _state;
		private readonly RescueRules _rescueRules;
		private readonly CompanyBalance _balance;
		private OfficeGridDefinition _officeGrid;

		public CompanySimulation(CompanyState state)
			: this(state, RescueRules.Disabled, null)
		{
		}

		public CompanySimulation(CompanyState state, RescueRules rescueRules)
			: this(state, rescueRules, null)
		{
		}

		public CompanySimulation(CompanyState state, RescueRules rescueRules, CompanyBalance balance)
			: this(state, rescueRules, balance, null)
		{
		}

		public CompanySimulation(
			CompanyState state,
			RescueRules rescueRules,
			CompanyBalance balance,
			OfficeGridDefinition officeGrid
		)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_rescueRules = rescueRules ?? throw new ArgumentNullException(nameof(rescueRules));
			_balance = balance;
			if (balance == null)
			{
				_officeGrid = officeGrid ?? OfficeGridDefinition.LegacyAndroid;
			}
			else
			{
				_state.OfficeId = string.IsNullOrWhiteSpace(_state.OfficeId) ? "garage" : _state.OfficeId;
				if (!balance.Content.TryGetOffice(_state.OfficeId, out OfficeContentDefinition office))
				{
					throw new ContentValidationException($"The company references unknown office '{_state.OfficeId}'.");
				}

				_officeGrid = officeGrid ?? new OfficeGridDefinition(office);
			}
			_state.Furniture ??= new List<FurnitureState>();
			_state.StoredFurniture ??= new List<FurnitureState>();
			_state.Candidates ??= new List<EmployeeCandidateState>();
			if (_balance != null)
			{
				foreach (FurnitureState furniture in _state.Furniture.Concat(_state.StoredFurniture))
				{
					if (furniture != null && string.IsNullOrWhiteSpace(furniture.DefinitionId) &&
						_balance.TryGetFurniture(furniture.Kind, out FurnitureContentDefinition definition))
					{
						furniture.DefinitionId = definition.Id;
					}
				}
			}
		}

		public int SettlementPeriodSeconds => _balance?.SettlementPeriodSeconds ?? PeriodSeconds;
		public int MonthlyRentCost => _balance != null && !_officeGrid.IsLegacyAndroid
			? _balance.GetOffice(_state.OfficeId).MonthlyCost
			: _balance?.MonthlyRent ?? MonthlyRent;
		public string OfficeId => _state.OfficeId;
		public int OfficeCapacity => _balance != null && !_officeGrid.IsLegacyAndroid
			? _balance.GetOffice(_state.OfficeId).Capacity
			: int.MaxValue;
		public int OfficePowerCapacity => _officeGrid.PowerCapacity;
		public int OfficeWidth => _officeGrid.Width;
		public int OfficeDepth => _officeGrid.Depth;
		public int OfficeColumns => _officeGrid.IsLegacyAndroid ? OfficeGrid.Columns(_state.Expanded) : _officeGrid.Width;
		public GridCell OfficeEntrance => _officeGrid.Entrance;
		public bool ShowsLegacyAnnex => _officeGrid.IsLegacyAndroid && _state.Expanded;
		public int QaStandCost => FurniturePrice(FurnitureKind.QaStand);
		public int ExpansionCost => _balance?.ExpansionCost ?? ExpansionPrice;
		public int ExpansionReputationRequired => _balance?.ExpansionReputationRequired ?? ExpansionReputation;
		public int DebtRepaymentBasisPoints => _balance?.DebtRepaymentBasisPoints ?? 2500;
		public int ContractAdvanceBasisPoints => _balance?.ContractAdvanceBasisPoints ?? 2500;
		public int ContractLatePenaltyBasisPoints => _balance?.ContractLatePenaltyBasisPoints ?? 2000;
		public int FurnitureResaleBasisPoints => _balance?.FurnitureResaleBasisPoints ?? 5000;
		public int MentorTrainingSpeedBasisPoints => _balance?.MentorTrainingSpeedBasisPoints ?? 2500;
		public int MentorCapacityCostBasisPoints => _balance?.MentorCapacityCostBasisPoints ?? 2000;
		public int BaseWorkPerWeek => _balance?.BaseWorkPerWeek ?? 8;
		public int EffectiveSecondsPerWeek => _balance?.SecondsPerWeek ?? SecondsPerWeek;
		public int CrunchMaximumWeeks => _balance?.CrunchMaximumWeeks ?? 0;
		public int CrunchRateBasisPoints => _balance?.CrunchRateBasisPoints ?? 0;
		public int FatigueWorkGain => _balance?.FatigueWorkGain ?? 0;
		public int FatigueRestRecovery => _balance?.FatigueRestRecovery ?? 0;
		public int MotivationCrunchLoss => _balance?.MotivationCrunchLoss ?? 0;
		public int CrunchFatigueGain => Math.Min(100, FatigueWorkGain * 2);
		public bool HasWellbeingRules => _balance != null;
		public long CrunchEndsAt => _state.CrunchEndsAt;
		public bool IsCrunchActive => _state.CrunchEndsAt > _state.GameSeconds;
		public int CrunchWeeksRemaining
		{
			get
			{
				if (!IsCrunchActive)
				{
					return 0;
				}

				long remaining = _state.CrunchEndsAt - _state.GameSeconds;
				return checked((int)((remaining - 1) / EffectiveSecondsPerWeek + 1));
			}
		}
		public bool CanStartTeamCrunch => HasWellbeingRules && !IsCrunchActive && HasCrunchEligibleWorker();
		public ContentRegistry Content => _balance?.Content;
		public int FurnitureSaleValue(int paidPrice) => checked((int)((long)paidPrice * FurnitureResaleBasisPoints / 10000));

		public long MonthlySalary(int definitionId) => _balance != null && definitionId <= 2
			? _balance.StartingEmployeeSalary
			: EmployeeCatalog.Get(definitionId).Salary;

		public long MonthlySalary(EmployeeState employee) => employee.Salary > 0
			? employee.Salary
			: MonthlySalary(employee.DefinitionId);

		public int SupportWorkRate(EmployeeState worker)
		{
			int roleRate = EmployeeCatalog.WorkRatePercent(EmployeeCatalog.RoleOf(worker), "support", _balance?.Content);
			long rate = (long)BaseWorkPerWeek * (75 + 25 * EmployeeCatalog.SkillOf(worker)) * roleRate / 100;
			int traitBonus = TraitWorkRateBonusBasisPoints(worker, "support", _state.Furniture);
			rate = rate * (10000 + traitBonus) / 10000;
			rate = rate * MentorCapacityRemainingBasisPoints(worker.Id) / 10000;
			rate = ApplyEmployeeRateFactors(worker, rate);
			return checked((int)rate);
		}

		public bool CanSupport(EmployeeRole role) => EmployeeCatalog.CanSupport(role, _balance?.Content);

		public int ContractAdvanceAmount(int templateId)
		{
			if (!OrderCatalog.IsKnown(templateId))
			{
				throw new ArgumentOutOfRangeException(nameof(templateId));
			}

			return AdvancePayment(OrderCatalog.Get(templateId));
		}

		public long TrainingDurationSeconds(bool hasMentor) => TrainingDurationSeconds(
			hasMentor ? MentorTrainingSpeedBasisPoints : 0
		);

		public long TrainingDurationSeconds(int speedBonusBasisPoints) =>
			checked(90L * 10000 / (10000 + speedBonusBasisPoints));

		public int FurniturePrice(FurnitureKind kind)
		{
			if (_balance != null && _balance.TryGetFurniture(kind, out FurnitureContentDefinition definition))
			{
				return OfficeGrid.Price(definition);
			}

			return OfficeGrid.LegacyPrice(kind);
		}

		public CommandResult ExecuteCommand(CompanyCommand command)
		{
			if (command == null)
			{
				throw new ArgumentNullException(nameof(command));
			}
			if (_state.IsBankrupt && command is not CloseCompanyCommand)
			{
				return CommandResult.Rejected("company.closed");
			}
			bool clearsFurnitureUndo = command is not UndoFurnitureCommand;
			FurnitureUndoState previousFurnitureUndo = _state.FurnitureUndo;
			if (clearsFurnitureUndo)
			{
				_state.FurnitureUndo = null;
			}

			CommandResult result = command.Execute(this, _state);
			if (clearsFurnitureUndo && !result.Succeeded && _state.FurnitureUndo == null)
			{
				_state.FurnitureUndo = previousFurnitureUndo;
			}

			return result;
		}

		public bool IsBankrupt => _state.IsBankrupt;

		public int OrderReward(OrderState order)
		{
			if (order == null)
			{
				throw new ArgumentNullException(nameof(order));
			}
			if (!OrderCatalog.IsKnown(order.TemplateId))
			{
				throw new ArgumentOutOfRangeException(nameof(order));
			}

			if (order.TemplateId == OrderCatalog.RescueId)
			{
				return _rescueRules.Enabled ? _rescueRules.Reward : 0;
			}

			return OrderCatalog.Get(order.TemplateId).Price;
		}

		public bool CanDeclineRescue => !_state.IsBankrupt && IsRescueCrisis() &&
			_state.RestructuringEndsAt > 0 && _state.GameSeconds >= _state.RestructuringEndsAt;

		public bool CloseCompany()
		{
			if (_state.IsBankrupt)
			{
				return false;
			}

			_state.IsBankrupt = true;
			_state.Orders.RemoveAll(order => order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered);
			return true;
		}

		public bool DeclineRescue()
		{
			if (!CanDeclineRescue)
			{
				return false;
			}

			return CloseCompany();
		}

		public static CompanyState Create(long utcSeconds, int seed)
			=> Create(utcSeconds, seed, null, null);

		public static CompanyState Create(
			long utcSeconds,
			int seed,
			CompanyBalance balance,
			OfficeGridDefinition officeGrid = null
		)
		{
			CompanyState state = new()
			{
				Schema = Schema, UtcSeconds = utcSeconds, Seed = seed, NextOrderId = 1,
				OfficeId = balance == null ? null : "garage",
				NextCandidateId = 1
			};
			FinanceSystem.Initialize(state.Finance, balance?.StartingCash ?? StartingCash);
			CompanySimulation simulation = new(state, RescueRules.Disabled, balance, officeGrid);
			simulation.InitializeOffice(false);
			EmployeeCatalog.InitializePeople(state, balance);
			foreach (EmployeeState employee in state.Employees)
			{
				employee.Motivation = balance?.StartingMotivation ?? 80;
				employee.Fatigue = balance?.StartingFatigue ?? 0;
			}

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
			{
				return false;
			}

			OrderDefinition definition = OrderCatalog.Get(order.TemplateId);
			if (order.TemplateId != OrderCatalog.RescueId && ((!order.LegacyOffer && !DistrictUnlocked(OrderCatalog.DistrictOf(order.TemplateId), _state.Chapter))
				|| ClientAlreadyWorking(order)))
			{
				return false;
			}

			RecipePreview recipe = PreviewRecipe(order.TemplateId, rush, reuse);
			if (rush &&
				(order.TemplateId == OrderCatalog.RescueId || recipe.ExpectedQuality < definition.QualityThreshold))
			{
				return false;
			}

			if (order.TemplateId == OrderCatalog.RescueId && !CanRescue())
			{
				return false;
			}
			int advance = AdvancePayment(definition);
			if (order.TemplateId != OrderCatalog.RescueId &&
				!FinanceSystem.CanReceive(_state.Finance, advance, CashReason.Advance, order.Id, _state.GameSeconds,
					SettlementPeriodSeconds, DebtRepaymentBasisPoints))
			{
				return false;
			}

			order.Rush = rush;
			order.ReusedModules = recipe.Reused;
			order.RecipeDebt = recipe.Debt;
			foreach (Capability capability in Capabilities(recipe.Reused))
				order.Pins.Add(new ModulePin { Capability = capability, Version = LatestModule(capability).Version });
			order.DueAt = _state.GameSeconds + definition.DueSeconds;
			if (order.TemplateId == OrderCatalog.RescueId)
			{
				_state.RescuesThisCrisis = checked(_state.RescuesThisCrisis + 1);
				_state.RescueCooldownEndsAt = checked(_state.GameSeconds + _rescueRules.CooldownSeconds);
				Start(order, OrderStage.Development);
				return true;
			}

			Start(order, OrderStage.Research);
			Receive(advance, CashReason.Advance, order.Id);
			RefillBoard();
			RefreshRescueOffer();
			return true;
		}

		public bool SetPriority(int orderId, int priority)
		{
			OrderState order = Find(orderId);
			if (order == null || !order.Active || priority < 0 || priority > 2)
			{
				return false;
			}

			order.Priority = priority;
			return true;
		}

		public bool Cancel(int orderId)
		{
			OrderState order = Find(orderId);
			if (order == null || !order.Active || order.TemplateId == OrderCatalog.RescueId)
			{
				return false;
			}

			int refund = AdvancePayment(OrderCatalog.Get(order.TemplateId));
			Charge(refund, CashReason.Refund, order.Id);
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
			{
				return false;
			}

			order.Rush = false;
			Start(order, OrderStage.Verification);
			return true;
		}

		public AdvanceReport AdvanceTo(long utcSeconds, bool offline)
		{
			bool rollback = utcSeconds < _state.UtcSeconds;
			if (_state.IsBankrupt)
			{
				_state.UtcSeconds = Math.Max(_state.UtcSeconds, utcSeconds);
				AdvanceReport closedReport = ClosedReport();
				closedReport.ClockRolledBack = rollback;
				return closedReport;
			}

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
			{
				throw new ArgumentOutOfRangeException(nameof(seconds));
			}
			if (_state.IsBankrupt)
			{
				return ClosedReport();
			}
			if (seconds > 0)
			{
				_state.FurnitureUndo = null;
			}

			long end = checked(_state.GameSeconds + seconds);
			long receipts = _state.Finance.Receipts;
			long payments = _state.Finance.Payments;
			List<int> released = new();

			while (_state.GameSeconds < end)
			{
				RefreshEvents();
				List<WorkAssignment> assignments = Schedule();
				List<OperationWork> operations = ScheduleOperations(assignments);
				long now = _state.GameSeconds;
				long period = now + SettlementPeriodSeconds - now % SettlementPeriodSeconds;
				long next = Math.Min(end, period);
				long secondsToWeekBoundary = EffectiveSecondsPerWeek - now % EffectiveSecondsPerWeek;
				if (secondsToWeekBoundary <= next - now)
				{
					next = now + secondsToWeekBoundary;
				}
				if (_state.CrunchEndsAt > now)
				{
					next = Math.Min(next, _state.CrunchEndsAt);
				}
				if (_state.NextEventAt > now)
				{
					next = Math.Min(next, _state.NextEventAt);
				}
				if (_state.Notice != null)
				{
					next = Math.Min(next, _state.Notice.ExpiresAt);
				}
				foreach (OperationWork work in operations)
					next = Math.Min(next, now + (work.Remaining + work.Rate - 1) / work.Rate);

				foreach (EmployeeState worker in _state.Employees)
				{
					if (worker.TrainingEndsAt > now)
					{
						next = Math.Min(next, worker.TrainingEndsAt);
					}
				}

				foreach (OrderState order in _state.Orders)
				{
					if (order.Active && !order.Late && order.DueAt > now)
					{
						next = Math.Min(next, order.DueAt);
					}
				}

				foreach (WorkAssignment assignment in assignments)
				{
					next = Math.Min(
						next,
						now + (assignment.Order.RemainingWork + assignment.Rate - 1) / assignment.Rate
					);
				}

				_state.GameSeconds = next;
				RunAdvancePipeline(assignments, operations, now, next, period, released);
				RefreshRescueOffer();
			}

			List<WorkAssignment> remaining = Schedule();
			List<OperationWork> remainingOperations = ScheduleOperations(remaining);
			return new AdvanceReport
			{
				Seconds = seconds,
				Income = _state.Finance.Receipts - receipts,
				Spending = _state.Finance.Payments - payments,
				Released = released,
				FreeWorkers = _state.Employees.Count(item => item.TrainingEndsAt == 0 && !item.Resting) -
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

		private static AdvanceReport ClosedReport() => new()
		{
			Released = Array.Empty<int>(),
			Workers = Array.Empty<WorkerActivity>(),
			Blocked = Array.Empty<OrderBlock>(),
			RunningOperations = Array.Empty<int>()
		};

		private List<WorkAssignment> Schedule()
		{
			List<WorkAssignment> assignments = new();
			HashSet<int> occupiedWorkers = new();
			List<FurnitureState> stands = QaSlotFurniture(_state.Furniture);
			foreach (OrderState order in _state.Orders.Where(order => order.Active)
				.OrderByDescending(order => order.Priority).ThenBy(order => order.Id))
			{
				if (order.Stage == OrderStage.Rework || (order.Stage == OrderStage.Verification && stands.Count == 0))
				{
					continue;
				}

				EmployeeState worker = EligibleWorkers(order)
					.Where(item => !occupiedWorkers.Contains(item.Id))
					.OrderByDescending(item => item.OrderId == order.Id)
					.ThenByDescending(item => Rate(item, order.Stage, null)).ThenBy(item => item.Id).FirstOrDefault();
				if (worker == null && order.TemplateId == OrderCatalog.RescueId)
				{
					assignments.Add(new WorkAssignment(order, 1000, 0));
				}
				if (worker == null)
				{
					continue;
				}

				FurnitureState stand = order.Stage == OrderStage.Verification
					? stands.OrderByDescending(item => Rate(worker, order.Stage, item)).ThenBy(item => item.Id).First()
					: null;
				if (stand != null)
				{
					stands.Remove(stand);
				}

				assignments.Add(new WorkAssignment(order, Rate(worker, order.Stage, stand), worker.Id));
				occupiedWorkers.Add(worker.Id);
			}

			return assignments;
		}

		private BlockReason GetBlock(OrderState order, List<WorkAssignment> active)
		{
			if (order.Stage == OrderStage.Rework)
			{
				return BlockReason.Rework;
			}

			if (order.Stage == OrderStage.Verification && !_state.HasQaStand)
			{
				return BlockReason.QaStand;
			}

			if (active.Any(assignment => assignment.Order == order))
			{
				return BlockReason.None;
			}

			if (EligibleWorkers(order).Any())
			{
				return BlockReason.Queue;
			}

			if (_state.Employees.Any(worker => !HasInstalledDesk(worker) && worker.TrainingEndsAt == 0 &&
				!worker.SupportDuty && (worker.OrderId == 0 || worker.OrderId == order.Id) &&
				EmployeeCatalog.RolePercent(EmployeeCatalog.RoleOf(worker), order.Stage, _balance?.Content) > 0))
			{
				return BlockReason.NoDesk;
			}

			return BlockReason.NoWorker;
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
			long recurringIncome = 0;
			RecordEmployeeWork(assignments, operations, now, next);

			foreach (AdvancePhase phase in AdvancePipeline)
			{
				switch (phase)
				{
					case AdvancePhase.Completion:
						foreach (OperationWork work in operations)
							work.Advance(next - now);

						foreach (WorkAssignment assignment in assignments)
						{
							assignment.Order.RemainingWork = (int)Math.Max(
								0,
								assignment.Order.RemainingWork - (next - now) * assignment.Rate
							);
						}

						foreach (WorkAssignment assignment in assignments.OrderBy(item => item.Order.Id))
						{
							if (assignment.Order.RemainingWork == 0)
							{
								if (assignment.Order.Stage == OrderStage.Verification && assignment.EmployeeId != 0)
								{
									EmployeeState worker = _state.Employees.Find(item => item.Id == assignment.EmployeeId);
									TraitContentDefinition trait = EmployeeCatalog.TraitOf(worker, _balance?.Content);
									assignment.Order.QualitySpecialist = trait == null &&
										EmployeeCatalog.Get(worker.DefinitionId).Trait == EmployeeTrait.Quality;
									assignment.Order.QualityBonusBasisPoints = trait?.EffectType == TraitEffectType.QaQuality
										? Math.Max(0, trait.AmountBasisPoints)
										: 0;
								}

								if (CompleteStage(assignment.Order))
								{
									completedOrders.Add(assignment.Order);
								}
							}
						}

						break;
					case AdvancePhase.Release:
						foreach (OrderState order in completedOrders)
							ReleaseOrder(order, released);

						foreach (OrderState order in _state.Orders)
						{
							if (order.Active && order.DueAt <= next)
							{
								order.Late = true;
							}
						}

						foreach (EmployeeState worker in _state.Employees)
						{
							if (worker.TrainingEndsAt != 0 && worker.TrainingEndsAt == next)
							{
								worker.Skill = EmployeeCatalog.SkillOf(worker) + 1;
								worker.TrainingEndsAt = 0;
								worker.MentorId = 0;
							}
						}

						if (next % EffectiveSecondsPerWeek == 0)
						{
							UpdateEmployeeWellbeing();
						}

						if (_state.CrunchEndsAt > 0 && _state.CrunchEndsAt <= next)
						{
							_state.CrunchEndsAt = 0;
						}

						foreach (OperationWork work in operations.Where(item => item.Job != null && item.Job.Remaining == 0 &&
							_state.Operations.Contains(item.Job)).OrderBy(item => item.Job.Id))
							FinishOperation(work.Job);

						break;
					case AdvancePhase.RevenueAndSupport:
						if (next == period)
						{
							recurringIncome = SettleRevenueAndSupport();
						}

						break;
					case AdvancePhase.Expenses:
						if (next == period)
						{
							SettleExpenses(recurringIncome);
						}

						break;
					case AdvancePhase.MarketAndEvents:
						RefreshEvents();
						break;
					default:
						throw new ArgumentOutOfRangeException(nameof(phase));
				}
			}
		}

		private void RecordEmployeeWork(
			List<WorkAssignment> assignments,
			List<OperationWork> operations,
			long now,
			long next
		)
		{
			if (next <= now)
			{
				return;
			}

			foreach (WorkAssignment assignment in assignments)
			{
				if (assignment.EmployeeId > 0 && assignment.Rate > 0)
				{
					MarkEmployeeWorked(assignment.EmployeeId, now);
				}
			}

			foreach (OperationWork operation in operations)
			{
				if (operation.Employee > 0 && operation.Rate > 0)
				{
					MarkEmployeeWorked(operation.Employee, now);
				}
			}
		}

		private void MarkEmployeeWorked(int employeeId, long now)
		{
			EmployeeState employee = _state.Employees.Find(item => item.Id == employeeId);
			if (employee == null)
			{
				return;
			}

			employee.WorkedThisWeek = true;
			if (_state.CrunchEndsAt > now)
			{
				employee.CrunchWorkedThisWeek = true;
			}
		}

		private void UpdateEmployeeWellbeing()
		{
			foreach (EmployeeState employee in _state.Employees)
			{
				if (employee.Resting)
				{
					employee.Fatigue = Math.Max(0, employee.Fatigue - FatigueRestRecovery);
					if (employee.Fatigue == 0)
					{
						employee.Resting = false;
					}
				}
				else if (employee.WorkedThisWeek)
				{
					int fatigueGain = employee.CrunchWorkedThisWeek ? CrunchFatigueGain : FatigueWorkGain;
					employee.Fatigue = Math.Min(100, employee.Fatigue + fatigueGain);
					if (employee.CrunchWorkedThisWeek)
					{
						employee.Motivation = Math.Max(0, employee.Motivation - MotivationCrunchLoss);
					}
				}

				employee.WorkedThisWeek = false;
				employee.CrunchWorkedThisWeek = false;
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
			if (!rescue && order.QualityBonusBasisPoints > 0)
			{
				order.Quality = Math.Min(100,
					(int)((long)order.Quality * (10000 + order.QualityBonusBasisPoints) / 10000));
			}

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
			int payout = rescue ? _rescueRules.Reward : definition.Price - AdvancePayment(definition);
			if (order.Late && !rescue)
			{
				payout -= (int)((long)payout * ContractLatePenaltyBasisPoints / 10000);
			}
			else
			{
				_state.Reputation += definition.Reputation;
			}

			Receive(payout, CashReason.Release, order.Id);
			if (!order.Late)
			{
				Receive(order.DeadlineBonus, CashReason.EventReward, order.Id);
			}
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
					recurringIncome = checked(recurringIncome + payment);
					Receive(payment, CashReason.Subscription, order.Id);
				}

				int demand = SupportDemand(order) * SupportUnit;
				order.SupportBacklog = Math.Min(order.SupportBacklog + demand, 6 * demand);
			}

			return recurringIncome;
		}

		private void SettleExpenses(long recurringIncome)
		{
			long payroll = _state.Employees.Aggregate(0L, (total, item) => checked(total + MonthlySalary(item)));
			Charge(payroll, CashReason.Payroll);
			Charge(MonthlyRentCost, CashReason.Rent);
			_state.LastOperatingProfit = checked((int)(recurringIncome - payroll - MonthlyRentCost));
			_state.PositivePeriods = _state.LastOperatingProfit > 0 ? Math.Min(2, _state.PositivePeriods + 1) : 0;
			UpdateCampaign();
		}

		private void Charge(long amount, CashReason reason, int projectId = 0)
		{
			FinanceSystem.Charge(_state.Finance, amount, reason, projectId, _state.GameSeconds, SettlementPeriodSeconds);
		}

		private void Receive(long amount, CashReason reason, int projectId)
		{
			FinanceSystem.Receive(_state.Finance, amount, reason, projectId, _state.GameSeconds, SettlementPeriodSeconds,
				DebtRepaymentBasisPoints);
		}

		private void Spend(long amount, CashReason reason, int projectId = 0)
		{
			FinanceSystem.Spend(_state.Finance, amount, reason, projectId, _state.GameSeconds, SettlementPeriodSeconds);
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
				{
					candidates.AddRange(RecoveryContracts());
				}
				if (candidates.Count == 0)
				{
					break;
				}

				int candidateIndex = SeededRandom.NextInt(_state, RandomStream.Market, candidates.Count);
				Offer(candidates[candidateIndex]);
			}
		}

		private bool IsRescueCrisis() => _rescueRules.Enabled && !_state.IsBankrupt &&
			_state.Finance.Cash <= _rescueRules.CashThreshold &&
			!_state.Orders.Any(order => order.Active && order.TemplateId != OrderCatalog.RescueId);

		private bool CanRescue() => IsRescueCrisis() &&
			!_state.Orders.Any(order => order.Active && order.TemplateId == OrderCatalog.RescueId) &&
			_state.RescuesThisCrisis < _rescueRules.MaximumPerCrisis &&
			_state.GameSeconds >= _state.RescueCooldownEndsAt;

		public bool RefreshRescueOffer()
		{
			bool changed = false;
			bool crisis = IsRescueCrisis();
			if (crisis && _state.RestructuringEndsAt == 0)
			{
				_state.RestructuringEndsAt = checked(_state.GameSeconds + _rescueRules.RestructuringSeconds);
				changed = true;
			}
			else if (!crisis && !_state.IsBankrupt)
			{
				if (_state.RestructuringEndsAt != 0 || _state.RescuesThisCrisis != 0)
				{
					changed = true;
				}

				_state.RestructuringEndsAt = 0;
				_state.RescuesThisCrisis = 0;
			}

			bool available = CanRescue();
			OrderState offer = _state.Orders.Find(order =>
				order.TemplateId == OrderCatalog.RescueId && order.Stage == OrderStage.Offered
			);
			if (available && offer == null)
			{
				Offer(OrderCatalog.RescueId);
				changed = true;
			}
			else if (!available && offer != null)
			{
				_state.Orders.Remove(offer);
				changed = true;
			}

			return changed;
		}

		private void Offer(int templateId)
		{
			_state.Orders.Add(new OrderState { Id = _state.NextOrderId++, TemplateId = templateId });
		}

		private OrderState Find(int id) => _state.Orders.Find(order => order.Id == id);
		private int AdvancePayment(OrderDefinition definition) =>
			(int)((long)definition.Price * ContractAdvanceBasisPoints / 10000);

		private void Start(OrderState order, OrderStage stage)
		{
			order.Stage = stage;
			order.RemainingWork = OrderCatalog.Get(order.TemplateId).Work(stage, order.Rush);
			if (stage == OrderStage.Development)
			{
				order.RemainingWork -= OrderCatalog.WorkSaved(order.TemplateId, order.ReusedModules);
			}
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