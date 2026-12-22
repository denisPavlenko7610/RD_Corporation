using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public sealed class OrderDefinition
	{
		public string ClientKey { get; }
		public int Price { get; }
		public int DueSeconds { get; }
		public int Reputation { get; }
		public int Subscription { get; }
		public int QualityThreshold { get; }
		public int Complexity { get; }
		public int DevelopmentUnits => _development;
		private readonly int _research;
		private readonly int _development;
		private readonly int _verification;

		internal OrderDefinition(
			string clientKey,
			int price,
			int dueMinutes,
			int reputation,
			int subscription,
			int qualityThreshold,
			int complexity,
			int research,
			int development,
			int verification
		)
		{
			ClientKey = clientKey;
			Price = price;
			DueSeconds = dueMinutes * 60;
			Reputation = reputation;
			Subscription = subscription;
			QualityThreshold = qualityThreshold;
			Complexity = complexity;
			_research = research;
			_development = development;
			_verification = verification;
		}

		internal int Work(OrderStage stage, bool rush)
		{
			return stage switch
			{
				OrderStage.Research => _research * 6000,
				OrderStage.Development => _development * 6000,
				OrderStage.Verification => _verification * (rush ? 4500 : 6000),
				_ => throw new ArgumentOutOfRangeException(nameof(stage))
			};
		}
	}

	public static class OrderCatalog
	{
		public const int RescueId = 5;

		private static readonly OrderDefinition[] Definitions =
		{
			new OrderDefinition("workshop", 1600, 15, 3, 60, 60, 0, 8, 25, 12),
			new OrderDefinition("clinic", 2200, 20, 3, 80, 65, 3, 10, 38, 18),
			new OrderDefinition("store", 2700, 30, 4, 95, 67, 5, 12, 48, 20),
			new OrderDefinition("club", 3000, 35, 4, 115, 68, 5, 14, 54, 22),
			new OrderDefinition("carrier", 3600, 45, 5, 150, 70, 8, 15, 63, 25),
			new OrderDefinition("rescue", 0, 15, 0, 0, 0, 0, 0, 12, 0),
			new OrderDefinition("workshop", 2300, 22, 3, 110, 63, 3, 10, 37, 15),
			new OrderDefinition("clinic", 2900, 25, 4, 130, 65, 4, 12, 46, 19),
			new OrderDefinition("grocer", 3050, 26, 4, 135, 66, 5, 13, 49, 19),
			new OrderDefinition("printer", 3250, 28, 4, 145, 68, 6, 14, 51, 20),
			new OrderDefinition("repair", 3400, 31, 4, 155, 68, 6, 14, 54, 22),
			new OrderDefinition("carrier", 3800, 34, 5, 190, 69, 6, 16, 61, 25),
			new OrderDefinition("grocer", 3950, 36, 5, 175, 70, 7, 16, 64, 25),
			new OrderDefinition("library", 4000, 36, 5, 170, 71, 7, 16, 63, 27),
			new OrderDefinition("marina", 4150, 38, 5, 185, 71, 7, 17, 67, 27),
			new OrderDefinition("observatory", 4350, 40, 5, 190, 72, 8, 18, 72, 30),
			new OrderDefinition("museum", 4500, 42, 6, 195, 73, 8, 18, 76, 31),
			new OrderDefinition("library", 4750, 44, 6, 205, 74, 8, 20, 79, 32),
			new OrderDefinition("marina", 4950, 45, 6, 220, 75, 8, 21, 82, 34)
		};

		public static IReadOnlyList<int> Contracts { get; } = Array.AsReadOnly(Enumerable.Range(0, Definitions.Length)
			.Where(id => id != RescueId).ToArray());

		public static OrderDefinition Get(int templateId) => Definitions[templateId];
		public static bool IsKnown(int templateId) => templateId >= 0 && templateId < Definitions.Length;

		public static Capability Requirements(int templateId) => templateId switch
		{
			0 => Capability.Slots,
			1 or 3 => Capability.Slots | Capability.Reminders,
			2 => Capability.Reports,
			4 => Capability.Reports | Capability.Reminders,
			6 => Capability.Slots | Capability.Catalog,
			7 => Capability.Slots | Capability.Reminders | Capability.Roles,
			8 => Capability.Catalog | Capability.Import,
			9 => Capability.Import | Capability.Reports,
			10 => Capability.Roles | Capability.Reminders,
			11 => Capability.Routing | Capability.Reports | Capability.Reminders,
			12 => Capability.Catalog | Capability.Import | Capability.Roles,
			13 => Capability.Catalog | Capability.Audit,
			14 => Capability.Slots | Capability.Routing | Capability.Sync,
			15 => Capability.Reports | Capability.Sync | Capability.Audit,
			16 => Capability.Catalog | Capability.Roles | Capability.Audit,
			17 => Capability.Catalog | Capability.Audit | Capability.Sync,
			18 => Capability.Slots | Capability.Routing | Capability.Sync,
			_ => Capability.None
		};

		public static int WorkSaved(int templateId, Capability reused)
		{
			Capability required = Requirements(templateId);
			if (required == Capability.None || reused == Capability.None)
			{
				return 0;
			}

			int units = Get(templateId).DevelopmentUnits;
			return units * 6000 * Count(reused & required) * 2 / (5 * Count(required));
		}

		// Work an order needs when the given stage starts. Presentation uses it to show stage progress.
		public static int StageWork(int templateId, OrderStage stage, bool rush, Capability reused)
		{
			if (stage is not (OrderStage.Research or OrderStage.Development or OrderStage.Verification))
			{
				return 0;
			}

			int work = Get(templateId).Work(stage, rush);
			return stage == OrderStage.Development ? Math.Max(0, work - WorkSaved(templateId, reused)) : work;
		}

		public static District DistrictOf(int templateId) => templateId switch
		{
			4 or >= 8 and <= 12 => District.NorthMarket,
			>= 13 => District.QuietQuay,
			_ => District.ArtisanYard
		};

		public static int Prerequisite(int templateId) => templateId switch
		{
			6 => 0, 7 => 1, 11 => 4, 12 => 8, 17 => 13, 18 => 14, _ => -1
		};

		public static bool IsCapability(Capability capability) => (int)capability > 0
			&& (int)capability <= (int)Capability.Sync && (((int)capability & ((int)capability - 1)) == 0);

		private static int Count(Capability value)
		{
			int count = 0;
			for (int bits = (int)value; bits != 0; bits &= bits - 1)
				count++;

			return count;
		}
	}
}