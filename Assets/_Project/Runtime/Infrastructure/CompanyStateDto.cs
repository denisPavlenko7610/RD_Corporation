using System;
using System.Collections.Generic;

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
		public int NextOperationId;
		public int EventHistory;
		public long NextEventAt;
		public List<OfficeEvent> Notices = new();
		public List<OfficeOperation> Operations = new();
		public int NextFurnitureId;
		public int NextEmployeeId;
		public List<FurnitureState> Furniture = new();
		public List<EmployeeState> Employees = new();
		public List<ModuleState> Modules = new();
		public List<OrderState> Orders = new();
		public List<LedgerEntry> Ledger = new();

		public static CompanyStateDto FromState(CompanyState state)
		{
			if (state == null)
				throw new ArgumentNullException(nameof(state));

			return new CompanyStateDto
			{
				Schema = state.Schema,
				GameSeconds = state.GameSeconds,
				UtcSeconds = state.UtcSeconds,
				Seed = state.Seed,
				RandomCursors = state.RandomCursors,
				NextOrderId = state.NextOrderId,
				Cash = state.Cash,
				Debt = state.Debt,
				Receipts = state.Receipts,
				Payments = state.Payments,
				Reputation = state.Reputation,
				HasQaStand = state.HasQaStand,
				Expanded = state.Expanded,
				Chapter = state.Chapter,
				SelectedDistrict = state.SelectedDistrict,
				PositivePeriods = state.PositivePeriods,
				LastOperatingProfit = state.LastOperatingProfit,
				CompletedMigrations = state.CompletedMigrations,
				NextOperationId = state.NextOperationId,
				EventHistory = state.EventHistory,
				NextEventAt = state.NextEventAt,
				Notices = state.Notices,
				Operations = state.Operations,
				NextFurnitureId = state.NextFurnitureId,
				NextEmployeeId = state.NextEmployeeId,
				Furniture = state.Furniture,
				Employees = state.Employees,
				Modules = state.Modules,
				Orders = state.Orders,
				Ledger = state.Ledger
			};
		}

		public CompanyState ToState() => new()
		{
			Schema = Schema,
			GameSeconds = GameSeconds,
			UtcSeconds = UtcSeconds,
			Seed = Seed,
			RandomCursors = RandomCursors,
			NextOrderId = NextOrderId,
			Cash = Cash,
			Debt = Debt,
			Receipts = Receipts,
			Payments = Payments,
			Reputation = Reputation,
			HasQaStand = HasQaStand,
			Expanded = Expanded,
			Chapter = Chapter,
			SelectedDistrict = SelectedDistrict,
			PositivePeriods = PositivePeriods,
			LastOperatingProfit = LastOperatingProfit,
			CompletedMigrations = CompletedMigrations,
			NextOperationId = NextOperationId,
			EventHistory = EventHistory,
			NextEventAt = NextEventAt,
			Notices = Notices,
			Operations = Operations,
			NextFurnitureId = NextFurnitureId,
			NextEmployeeId = NextEmployeeId,
			Furniture = Furniture,
			Employees = Employees,
			Modules = Modules,
			Orders = Orders,
			Ledger = Ledger
		};
	}
}