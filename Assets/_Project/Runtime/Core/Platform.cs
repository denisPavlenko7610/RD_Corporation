using System;

namespace RD.Corporation
{
	[Flags]
	public enum Capability
	{
		None = 0,
		Slots = 1,
		Reminders = 2,
		Reports = 4,
		Import = 8,
		Roles = 16,
		Catalog = 32,
		Routing = 64,
		Audit = 128,
		Sync = 256
	}

	[Serializable]
	public sealed class ModuleState
	{
		public Capability Capability;
		public int Debt;
		public int Version = 1;
	}

	[Serializable]
	public sealed class ModulePin
	{
		public Capability Capability;
		public int Version;
	}

	public enum OfficeEventKind
	{
		FirstRelease = 1,
		Deadline = 2,
		Pilot = 4,
		AnnexWelcome = 8,
		SupportRetainer = 16,
		MarketDeadline = 32,
		LibraryReview = 64,
		VersionGrant = 128,
		QuayAudit = 256,
		DistrictFestival = 512
	}

	[Serializable]
	public sealed class OfficeEvent
	{
		public OfficeEventKind Kind;
		public int OrderId;
		public Capability Capability;
		public long ExpiresAt;
	}

	[Serializable]
	public sealed class OfficeOperation
	{
		public int Id;
		public Capability Capability;
		public int Version;
		public int ClientId;
		public bool InQa;
		public int Remaining;
		public int Reward;
	}

	public readonly struct RecipePreview
	{
		public readonly Capability Required;
		public readonly Capability Reused;
		public readonly int DevelopmentWork;
		public readonly int SavedWork;
		public readonly int Debt;
		public readonly int ExpectedQuality;

		public RecipePreview(
			Capability required,
			Capability reused,
			int developmentWork,
			int savedWork,
			int debt,
			int quality
		)
		{
			Required = required;
			Reused = reused;
			DevelopmentWork = developmentWork;
			SavedWork = savedWork;
			Debt = debt;
			ExpectedQuality = quality;
		}
	}
}