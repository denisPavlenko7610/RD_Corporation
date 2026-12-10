using System;
using System.Collections.Generic;
using System.Linq;

namespace RD.Corporation
{
	public enum FurnitureKind
	{
		Desk,
		QaStand,
		MeetingTable,
		Kitchen,
		SupportDesk,
		Partition,
		PlanningBoard,
		QuietBooth,
		AutomationRack,
		Archive,
		CoffeeCart,
		ClientCounter
	}

	public enum PlacementIssue
	{
		Valid,
		Outside,
		Occupied,
		NoAccess,
		Unaffordable,
		AssignedDesk,
		MissingItem,
		Locked
	}

	[Serializable]
	public sealed class FurnitureState
	{
		public int Id;
		public FurnitureKind Kind;
		public int X;
		public int Z;
		public int Rotation;
		public int PaidPrice;
	}

	public static class OfficeGrid
	{
		public const int Width = 9;
		public const int AnnexWidth = 3;
		public static int Columns(bool expanded) => Width + (expanded ? AnnexWidth : 0);
		public const int Depth = 6;
		public static (int X, int Z) Entrance => (4, 0);

		public static int Price(FurnitureKind kind) => kind switch
		{
			FurnitureKind.Desk => 300,
			FurnitureKind.QaStand => 450,
			FurnitureKind.MeetingTable => 650,
			FurnitureKind.Kitchen => 500,
			FurnitureKind.SupportDesk => 420,
			FurnitureKind.Partition => 100,
			FurnitureKind.PlanningBoard => 240,
			FurnitureKind.QuietBooth => 500,
			FurnitureKind.AutomationRack => 540,
			FurnitureKind.Archive => 480,
			FurnitureKind.CoffeeCart => 290,
			FurnitureKind.ClientCounter => 620,
			_ => throw new ArgumentOutOfRangeException(nameof(kind))
		};

		public static District FurnitureDistrict(FurnitureKind kind) => kind switch
		{
			FurnitureKind.AutomationRack or FurnitureKind.Archive => District.NorthMarket,
			FurnitureKind.CoffeeCart or FurnitureKind.ClientCounter => District.QuietQuay,
			_ => District.ArtisanYard
		};

		public static bool SupportsClients(FurnitureKind kind) => kind is FurnitureKind.SupportDesk or FurnitureKind.ClientCounter;

		public static (int Width, int Depth) Size(FurnitureKind kind, int rotation)
		{
			(int width, int depth) = kind switch
			{
				FurnitureKind.QaStand or FurnitureKind.SupportDesk or FurnitureKind.ClientCounter or FurnitureKind.Archive
					or FurnitureKind.QuietBooth => (1, 2),
				FurnitureKind.MeetingTable => (2, 2),
				FurnitureKind.Kitchen or FurnitureKind.PlanningBoard => (2, 1),
				_ => (1, 1)
			};
			return rotation % 2 == 0 ? (width, depth) : (depth, width);
		}

		public static (int X, int Z) Approach(FurnitureState item)
		{
			(int width, int depth) = Size(item.Kind, item.Rotation);
			return item.Rotation switch
			{
				0 => (item.X, item.Z - 1),
				1 => (item.X - 1, item.Z + depth - 1),
				2 => (item.X + width - 1, item.Z + depth),
				_ => (item.X + width, item.Z)
			};
		}

		public static bool Covers(FurnitureState item, int x, int z)
		{
			(int width, int depth) = Size(item.Kind, item.Rotation);
			return x >= item.X && z >= item.Z && x - item.X < width && z - item.Z < depth;
		}

		public static PlacementIssue Validate(IReadOnlyList<FurnitureState> furniture) => Validate(furniture, false);

		public static PlacementIssue Validate(IReadOnlyList<FurnitureState> furniture, bool expanded)
		{
			HashSet<(int X, int Z)> occupied = new();
			foreach (FurnitureState item in furniture)
			{
				if (!Enum.IsDefined(typeof(FurnitureKind), item.Kind) || item.Rotation < 0 || item.Rotation > 3)
					return PlacementIssue.Outside;

				(int width, int depth) = Size(item.Kind, item.Rotation);
				if (item.X < 0 || item.X > Columns(expanded) - width || (item.X < Width && item.X + width > Width) || item.Z < 0 || item.Z > Depth - depth)
					return PlacementIssue.Outside;

				for (int x = item.X; x < item.X + width; x++)
				for (int z = item.Z; z < item.Z + depth; z++)
					if ((x, z) == Entrance || !occupied.Add((x, z)))
						return PlacementIssue.Occupied;
			}

			Dictionary<(int, int), int> reachable = Walk(Entrance, occupied, Columns(expanded) * Depth, expanded);
			return furniture.All(item => item.Kind == FurnitureKind.Partition || reachable.ContainsKey(Approach(item)))
				? PlacementIssue.Valid
				: PlacementIssue.NoAccess;
		}

		internal static Dictionary<(int, int), int> Nearby(
			FurnitureState origin,
			List<FurnitureState> furniture,
			int distance
		)
		{
			return Nearby(origin, furniture, distance, false);
		}

		internal static Dictionary<(int, int), int> Nearby(FurnitureState origin, List<FurnitureState> furniture, int distance, bool expanded)
		{
			return Walk(Approach(origin), Occupied(furniture), distance, expanded);
		}

		public static IReadOnlyList<(int X, int Z)> Route(FurnitureState item, IReadOnlyList<FurnitureState> layout) => Route(item, layout, false);

		public static IReadOnlyList<(int X, int Z)> Route(FurnitureState item, IReadOnlyList<FurnitureState> layout, bool expanded)
		{
			if (item.Kind == FurnitureKind.Partition)
				return Array.Empty<(int, int)>();

			(int X, int Z) cell = Approach(item);
			Dictionary<(int, int), int> reachable = Walk(Entrance, Occupied(layout), Columns(expanded) * Depth, expanded);
			if (!reachable.TryGetValue(cell, out int distance))
				return Array.Empty<(int, int)>();

			List<(int, int)> path = new() { cell };
			while (distance > 0)
			{
				(int, int)[] neighbours =
					{ (cell.X - 1, cell.Z), (cell.X + 1, cell.Z), (cell.X, cell.Z - 1), (cell.X, cell.Z + 1) };
				cell = neighbours.First(value => CanCross(cell, value) && reachable.TryGetValue(value, out int steps) && steps == distance - 1);
				path.Add(cell);
				distance--;
			}

			path.Reverse();
			return path;
		}

		private static HashSet<(int, int)> Occupied(IReadOnlyList<FurnitureState> furniture)
		{
			HashSet<(int, int)> occupied = new();
			foreach (FurnitureState item in furniture)
			{
				(int width, int depth) = Size(item.Kind, item.Rotation);
				for (int x = item.X; x < item.X + width; x++)
				for (int z = item.Z; z < item.Z + depth; z++)
					occupied.Add((x, z));
			}

			return occupied;
		}

		private static bool CanCross((int X, int Z) from, (int X, int Z) to) =>
			(from.X < Width) == (to.X < Width) || from.Z is 2 or 3;

		private static Dictionary<(int, int), int> Walk((int X, int Z) origin, HashSet<(int, int)> occupied, int limit, bool expanded)
		{
			Dictionary<(int, int), int> distances = new() { [origin] = 0 };
			Queue<(int X, int Z)> pending = new();
			pending.Enqueue(origin);
			while (pending.TryDequeue(out (int X, int Z) cell))
			{
				int next = distances[cell] + 1;
				if (next > limit)
					continue;

				Visit(cell.X + 1, cell.Z);
				Visit(cell.X - 1, cell.Z);
				Visit(cell.X, cell.Z + 1);
				Visit(cell.X, cell.Z - 1);

				void Visit(int x, int z)
				{
					if (x < 0 ||
						x >= Columns(expanded) ||
						!CanCross(cell, (x, z)) ||
						z < 0 ||
						z >= Depth ||
						occupied.Contains((x, z)) ||
						!distances.TryAdd((x, z), next))
						return;

					pending.Enqueue((x, z));
				}
			}

			return distances;
		}
	}
}