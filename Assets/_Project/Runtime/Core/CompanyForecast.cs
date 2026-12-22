using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed class CompanyForecast
	{
		private readonly IReadOnlyList<CompanyForecastScenario> _scenarios;

		internal CompanyForecast(long horizonSeconds, CompanyForecastScenario[] scenarios)
		{
			HorizonSeconds = horizonSeconds;
			_scenarios = Array.AsReadOnly(scenarios);
			long[] completed = scenarios.Where(item => item.EtaSeconds.HasValue)
				.Select(item => item.EtaSeconds.Value).ToArray();
			if (completed.Length > 0)
			{
				EarliestEtaSeconds = completed.Min();
			}

			if (completed.Length == scenarios.Length)
			{
				LatestEtaSeconds = completed.Max();
			}
		}

		public long HorizonSeconds { get; }
		public long? EarliestEtaSeconds { get; }
		public long? LatestEtaSeconds { get; }
		public bool HasCompleteRange => EarliestEtaSeconds.HasValue && LatestEtaSeconds.HasValue;
		public IReadOnlyList<CompanyForecastScenario> Scenarios => _scenarios;
		public IReadOnlyList<string> Assumptions { get; } = Array.AsReadOnly(new[]
		{
			"priorityRange",
			"currentState",
			"noFutureCommands"
		});
	}

	public sealed class CompanyForecastScenario
	{
		internal CompanyForecastScenario(
			int priority,
			long? etaSeconds,
			BlockReason blocker,
			bool horizonExceeded,
			string rejectionCode
		)
		{
			Priority = priority;
			EtaSeconds = etaSeconds;
			Blocker = blocker;
			HorizonExceeded = horizonExceeded;
			RejectionCode = rejectionCode;
		}

		public int Priority { get; }
		public long? EtaSeconds { get; }
		public BlockReason Blocker { get; }
		public bool HorizonExceeded { get; }
		public string RejectionCode { get; }
	}

	public static class CompanyForecaster
	{
		private const int DefaultPriority = 0;
		private const int HighPriority = 2;

		public static CompanyForecast Estimate(CompanyState state, int orderId, bool reuse, long horizonSeconds)
			=> Estimate(state, orderId, reuse, horizonSeconds, RescueRules.Disabled);

		public static CompanyForecast Estimate(
			CompanyState state,
			int orderId,
			bool reuse,
			long horizonSeconds,
			RescueRules rescueRules,
			CompanyBalance balance = null,
			OfficeGridDefinition officeGrid = null
		)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (rescueRules == null)
			{
				throw new ArgumentNullException(nameof(rescueRules));
			}
			if (horizonSeconds <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(horizonSeconds));
			}

			CompanyForecastScenario[] scenarios =
			{
				EstimateScenario(state, orderId, reuse, horizonSeconds, DefaultPriority, rescueRules, balance, officeGrid),
				EstimateScenario(state, orderId, reuse, horizonSeconds, HighPriority, rescueRules, balance, officeGrid)
			};
			return new CompanyForecast(horizonSeconds, scenarios);
		}

		private static CompanyForecastScenario EstimateScenario(
			CompanyState source,
			int orderId,
			bool reuse,
			long horizonSeconds,
			int priority,
			RescueRules rescueRules,
			CompanyBalance balance,
			OfficeGridDefinition officeGrid
		)
		{
			CompanyState state = CompanyStateCloner.DeepCopy(source);
			long startSeconds = state.GameSeconds;
			CompanySimulation simulation = new(state, rescueRules, balance, officeGrid);
			CommandResult accepted = simulation.ExecuteCommand(new AcceptOrderCommand(orderId, reuse: reuse));
			if (!accepted.Succeeded)
			{
				return new CompanyForecastScenario(priority, null, BlockReason.None, false, accepted.ErrorCode);
			}

			if (!simulation.SetPriority(orderId, priority))
			{
				return new CompanyForecastScenario(priority, null, BlockReason.None, false, "order.priority_rejected");
			}

			AdvanceReport report = simulation.Advance(horizonSeconds);
			FinanceTransaction release = state.Finance.Transactions.LastOrDefault(item => item.Reason == CashReason.Release && item.ProjectId == orderId);
			if (release != null)
			{
				return new CompanyForecastScenario(priority, checked(release.At - startSeconds), BlockReason.None, false, null);
			}

			BlockReason blocker = report.Blocked.FirstOrDefault(item => item.OrderId == orderId).Reason;
			return new CompanyForecastScenario(priority, null, blocker, true, null);
		}
	}

	internal static class CompanyStateCloner
	{
		public static CompanyState DeepCopy(CompanyState state)
		{
			return new CompanyState
			{
				Schema = state.Schema,
				GameSeconds = state.GameSeconds,
				UtcSeconds = state.UtcSeconds,
				Seed = state.Seed,
				RandomCursors = CloneList(state.RandomCursors, item => new RandomStreamCursor
				{
					Stream = item.Stream,
					Cursor = item.Cursor
				}),
				NextOrderId = state.NextOrderId,
				Finance = CloneFinance(state.Finance),
				Reputation = state.Reputation,
				HasQaStand = state.HasQaStand,
				Expanded = state.Expanded,
				Chapter = state.Chapter,
				SelectedDistrict = state.SelectedDistrict,
				PositivePeriods = state.PositivePeriods,
				LastOperatingProfit = state.LastOperatingProfit,
				CompletedMigrations = state.CompletedMigrations,
				RestructuringEndsAt = state.RestructuringEndsAt,
				RescueCooldownEndsAt = state.RescueCooldownEndsAt,
				CrunchEndsAt = state.CrunchEndsAt,
				RescuesThisCrisis = state.RescuesThisCrisis,
				IsBankrupt = state.IsBankrupt,
				NextOperationId = state.NextOperationId,
				EventHistory = state.EventHistory,
				NextEventAt = state.NextEventAt,
				Notices = CloneList(state.Notices, item => new OfficeEvent
				{
					Kind = item.Kind,
					OrderId = item.OrderId,
					Capability = item.Capability,
					ExpiresAt = item.ExpiresAt
				}),
				Operations = CloneList(state.Operations, item => new OfficeOperation
				{
					Id = item.Id,
					Capability = item.Capability,
					Version = item.Version,
					ClientId = item.ClientId,
					InQa = item.InQa,
					Remaining = item.Remaining,
					Reward = item.Reward
				}),
				NextFurnitureId = state.NextFurnitureId,
				NextEmployeeId = state.NextEmployeeId,
				NextCandidateId = state.NextCandidateId,
				Furniture = CloneList(state.Furniture, item => new FurnitureState
				{
					Id = item.Id,
					Kind = item.Kind,
					DefinitionId = item.DefinitionId,
					X = item.X,
					Z = item.Z,
					Rotation = item.Rotation,
					PaidPrice = item.PaidPrice
				}),
				Employees = CloneList(state.Employees, item => new EmployeeState
				{
					Id = item.Id,
					DefinitionId = item.DefinitionId,
					DeskId = item.DeskId,
					OrderId = item.OrderId,
					Skill = item.Skill,
					Name = item.Name,
					AvatarId = item.AvatarId,
					TraitId = item.TraitId,
					Role = item.Role,
					Salary = item.Salary,
					TrainingEndsAt = item.TrainingEndsAt,
					MentorId = item.MentorId,
					Motivation = item.Motivation,
					Fatigue = item.Fatigue,
					Resting = item.Resting,
					WorkedThisWeek = item.WorkedThisWeek,
					CrunchWorkedThisWeek = item.CrunchWorkedThisWeek,
					SupportDuty = item.SupportDuty
				}),
				Candidates = CloneList(state.Candidates, item => new EmployeeCandidateState
				{
					Id = item.Id,
					DefinitionId = item.DefinitionId,
					Name = item.Name,
					AvatarId = item.AvatarId,
					TraitId = item.TraitId,
					Role = item.Role,
					Skill = item.Skill,
					Salary = item.Salary,
					Fee = item.Fee
				}),
				Modules = CloneList(state.Modules, item => new ModuleState
				{
					Capability = item.Capability,
					Debt = item.Debt,
					Version = item.Version
				}),
				Orders = CloneList(state.Orders, item => new OrderState
				{
					Id = item.Id,
					TemplateId = item.TemplateId,
					Stage = item.Stage,
					Priority = item.Priority,
					RemainingWork = item.RemainingWork,
					DueAt = item.DueAt,
					Late = item.Late,
					Rush = item.Rush,
					Quality = item.Quality,
					ReusedModules = item.ReusedModules,
					PlatformModules = item.PlatformModules,
					RecipeDebt = item.RecipeDebt,
					QualitySpecialist = item.QualitySpecialist,
					QualityBonusBasisPoints = item.QualityBonusBasisPoints,
					Pins = CloneList(item.Pins, pin => new ModulePin { Capability = pin.Capability, Version = pin.Version }),
					SupportBacklog = item.SupportBacklog,
					DeadlineBonus = item.DeadlineBonus,
					Superseded = item.Superseded,
					LegacyOffer = item.LegacyOffer
				}),
				NextProjectId = state.NextProjectId,
				NextProductId = state.NextProductId,
				Projects = CloneList(state.Projects, item => new ProjectState
				{
					Id = item.Id,
					Title = item.Title,
					Stage = item.Stage,
					Recipe = item.Recipe?.Copy(),
					ProductId = item.ProductId
				}),
				Products = CloneList(state.Products, item => new ProductState
				{
					Id = item.Id,
					ProjectId = item.ProjectId,
					Title = item.Title,
					ReleasedAt = item.ReleasedAt,
					Status = item.Status
				}),
			};
		}

		private static FinanceState CloneFinance(FinanceState finance) => new()
		{
			OpeningCash = finance.OpeningCash,
			Cash = finance.Cash,
			Debt = finance.Debt,
			Receipts = finance.Receipts,
			Payments = finance.Payments,
			NextTransactionId = finance.NextTransactionId,
			Transactions = CloneList(finance.Transactions, item => new FinanceTransaction
			{
				Id = item.Id,
				At = item.At,
				Amount = item.Amount,
				Reason = item.Reason,
				ProjectId = item.ProjectId,
				PeriodId = item.PeriodId
			})
		};

		private static List<T> CloneList<T>(List<T> source, Func<T, T> clone) where T : class =>
			source?.Select(item => item == null ? null : clone(item)).ToList();
	}
}