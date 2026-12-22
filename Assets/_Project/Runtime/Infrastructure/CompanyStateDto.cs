using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	[Serializable]
	public sealed class CompanyStateDto
	{
		public int Schema;
		public long SnapshotRevision;
		public long GameSeconds;
		public long UtcSeconds;
		public int Seed;
		public List<RandomStreamCursor> RandomCursors = new();
		public int NextOrderId;
		// Fields below preserve the version 1–6 save shape.
		public long Cash;
		public long Debt;
		public long Receipts;
		public long Payments;
		public List<LegacyLedgerEntryDto> Ledger = new();
		public FinanceState Finance = new();
		public int Reputation;
		public bool HasQaStand;
		public bool Expanded;
		public string OfficeId;
		public CampaignChapter Chapter;
		public District SelectedDistrict;
		public int PositivePeriods;
		public int LastOperatingProfit;
		public int CompletedMigrations;
		public long RestructuringEndsAt;
		public long RescueCooldownEndsAt;
		public long CrunchEndsAt;
		public int RescuesThisCrisis;
		public bool IsBankrupt;
		public int NextOperationId;
		public int EventHistory;
		public long NextEventAt;
		public List<OfficeEvent> Notices = new();
		public List<OfficeOperation> Operations = new();
		public int NextFurnitureId;
		public int NextEmployeeId;
		public int NextCandidateId;
		public List<FurnitureState> Furniture = new();
		public List<FurnitureState> StoredFurniture = new();
		public bool HasFurnitureUndo;
		public FurnitureUndoState FurnitureUndo;
		public List<EmployeeState> Employees = new();
		public List<EmployeeCandidateState> Candidates = new();
		public List<ModuleState> Modules = new();
		public List<OrderState> Orders = new();
		public int NextProjectId;
		public int NextProductId;
		public List<ProjectState> Projects = new();
		public List<ProductState> Products = new();

		public static CompanyStateDto FromState(CompanyState state)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}

			CompanyStateDto dto = new()
			{
				Schema = state.Schema,
				GameSeconds = state.GameSeconds,
				UtcSeconds = state.UtcSeconds,
				Seed = state.Seed,
				RandomCursors = state.RandomCursors,
				NextOrderId = state.NextOrderId,
				Reputation = state.Reputation,
				HasQaStand = state.HasQaStand,
				Expanded = state.Expanded,
				OfficeId = state.OfficeId,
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
				Notices = state.Notices,
				Operations = state.Operations,
				NextFurnitureId = state.NextFurnitureId,
				NextEmployeeId = state.NextEmployeeId,
				NextCandidateId = state.NextCandidateId,
				Furniture = state.Furniture,
				StoredFurniture = state.StoredFurniture,
				HasFurnitureUndo = state.FurnitureUndo != null,
				FurnitureUndo = state.FurnitureUndo,
				Employees = state.Employees,
				Candidates = state.Candidates,
				Modules = state.Modules,
				Orders = state.Orders,
				NextProjectId = state.NextProjectId,
				NextProductId = state.NextProductId,
				Projects = state.Projects,
				Products = state.Products
			};

			if (state.Schema < CompanySimulation.FinanceSchema)
			{
				dto.Cash = state.Finance.Cash;
				dto.Debt = state.Finance.Debt;
				dto.Receipts = state.Finance.Receipts;
				dto.Payments = state.Finance.Payments;
				dto.Ledger = state.Finance.Transactions?.Select(item => new LegacyLedgerEntryDto
				{
					At = item.At,
					Amount = item.Amount,
					Reason = item.Reason,
					OrderId = item.ProjectId
				}).ToList();
				dto.Finance = null;
			}
			else
			{
				dto.Finance = state.Finance;
			}

			return dto;
		}

		public CompanyState ToState() => new()
		{
			Schema = Schema,
			GameSeconds = GameSeconds,
			UtcSeconds = UtcSeconds,
			Seed = Seed,
			RandomCursors = RandomCursors,
			NextOrderId = NextOrderId,
			Finance = Schema < CompanySimulation.FinanceSchema ? LegacyFinance() : Finance,
			Reputation = Reputation,
			HasQaStand = HasQaStand,
			Expanded = Expanded,
			OfficeId = OfficeId,
			Chapter = Chapter,
			SelectedDistrict = SelectedDistrict,
			PositivePeriods = PositivePeriods,
			LastOperatingProfit = LastOperatingProfit,
			CompletedMigrations = CompletedMigrations,
			RestructuringEndsAt = RestructuringEndsAt,
			RescueCooldownEndsAt = RescueCooldownEndsAt,
			CrunchEndsAt = CrunchEndsAt,
			RescuesThisCrisis = RescuesThisCrisis,
			IsBankrupt = IsBankrupt,
			NextOperationId = NextOperationId,
			EventHistory = EventHistory,
			NextEventAt = NextEventAt,
			Notices = Notices,
			Operations = Operations,
			NextFurnitureId = NextFurnitureId,
			NextEmployeeId = NextEmployeeId,
			NextCandidateId = NextCandidateId,
			Furniture = Furniture,
			StoredFurniture = StoredFurniture ?? new List<FurnitureState>(),
			FurnitureUndo = HasFurnitureUndo ? FurnitureUndo : null,
			Employees = Employees,
			Candidates = Candidates ?? new List<EmployeeCandidateState>(),
			Modules = Modules,
			Orders = Orders,
			NextProjectId = NextProjectId,
			NextProductId = NextProductId,
			Projects = Projects ?? new List<ProjectState>(),
			Products = Products ?? new List<ProductState>()
		};

		private FinanceState LegacyFinance() => new()
		{
			Cash = Cash,
			Debt = Debt,
			Receipts = Receipts,
			Payments = Payments,
			Transactions = Ledger?.Select(item => item == null ? null : new FinanceTransaction
			{
				At = item.At,
				Amount = item.Amount,
				Reason = item.Reason,
				ProjectId = item.OrderId
			}).ToList()
		};
	}

	[Serializable]
	public sealed class LegacyLedgerEntryDto
	{
		public long At;
		public long Amount;
		public CashReason Reason;
		public int OrderId;
	}
}