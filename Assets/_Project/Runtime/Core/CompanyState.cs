using System;
using System.Collections.Generic;

namespace RD.Corporation
{
	public enum OrderStage
	{
		Offered,
		Research,
		Development,
		Verification,
		Rework,
		Released,
		Cancelled,
		Support,
		Maintenance
	}

	public enum CashReason
	{
		Advance,
		Release,
		Refund,
		Subscription,
		Payroll,
		Rent,
		Equipment,
		DebtPayment,
		Hire,
		FurnitureSale,
		Training,
		Expansion,
		EventReward,
		Community
	}

	[Serializable]
	public sealed class CompanyState
	{
		public int Schema;
		public long GameSeconds;
		public long UtcSeconds;
		public int Seed;
		public List<RandomStreamCursor> RandomCursors = new();
		public int NextOrderId;
		public long Cash;
		public long Debt;
		public long Receipts;
		public long Payments;
		public int Reputation;
		public bool HasQaStand;
		public bool Expanded;
		public CampaignChapter Chapter;
		public District SelectedDistrict;
		public int PositivePeriods;
		public int LastOperatingProfit;
		public int CompletedMigrations;
		public int NextOperationId = 1;
		public int EventHistory;
		public long NextEventAt;
		public List<OfficeEvent> Notices = new();
		public OfficeEvent Notice
		{
			get => Notices.Count == 0 ? null : Notices[0];
			set
			{
				Notices.Clear();
				if (value != null)
					Notices.Add(value);
			}
		}
		public List<OfficeOperation> Operations = new();
		public int NextFurnitureId;
		public int NextEmployeeId;
		public List<FurnitureState> Furniture = new();
		public List<EmployeeState> Employees = new();
		public List<ModuleState> Modules = new();
		public List<OrderState> Orders = new();
		public List<LedgerEntry> Ledger = new();
	}

	[Serializable]
	public sealed class OrderState
	{
		public int Id;
		public int TemplateId;
		public OrderStage Stage;
		public int Priority;
		public int RemainingWork;
		public long DueAt;
		public bool Late;
		public bool Rush;
		public int Quality;
		public Capability ReusedModules;
		public Capability PlatformModules;
		public int RecipeDebt;
		public bool QualitySpecialist;
		public List<ModulePin> Pins = new();
		public int SupportBacklog;
		public int DeadlineBonus;
		public bool Superseded;
		public bool LegacyOffer;

		public bool Active => Stage >= OrderStage.Research && Stage <= OrderStage.Rework;
	}

	[Serializable]
	public sealed class LedgerEntry
	{
		public long At;
		public long Amount;
		public CashReason Reason;
		public int OrderId;
	}

	public enum BlockReason
	{
		None,
		Queue,
		QaStand,
		Rework,
		NoWorker
	}

	public readonly struct OrderBlock
	{
		public readonly int OrderId;
		public readonly BlockReason Reason;

		public OrderBlock(int orderId, BlockReason reason)
		{
			OrderId = orderId;
			Reason = reason;
		}
	}

	public sealed class AdvanceReport
	{
		public long Seconds { get; internal set; }
		public long SkippedSeconds { get; internal set; }
		public bool ClockRolledBack { get; internal set; }
		public long Income { get; internal set; }
		public long Spending { get; internal set; }
		public IReadOnlyList<int> Released { get; internal set; }
		public int FreeWorkers { get; internal set; }
		public IReadOnlyList<OrderBlock> Blocked { get; internal set; }
		public IReadOnlyList<WorkerActivity> Workers { get; internal set; }
		public int WaitingSupport { get; internal set; }
		public IReadOnlyList<int> RunningOperations { get; internal set; }
	}

	public readonly struct WorkerActivity
	{
		public readonly int EmployeeId;
		public readonly int OrderId;
		public readonly OrderStage Stage;

		public WorkerActivity(int employeeId, int orderId, OrderStage stage)
		{
			EmployeeId = employeeId;
			OrderId = orderId;
			Stage = stage;
		}
	}
}