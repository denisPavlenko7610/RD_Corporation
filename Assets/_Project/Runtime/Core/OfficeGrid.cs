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
		ClientCounter,
		// Appended for the definition-backed demo catalog; values are stored in saves, so never reorder.
		DevWorkstation,
		Sofa,
		Plant,
		TrainingStation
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
		Locked,
		UnknownDefinition,
		InsufficientPower,
		InUse
	}

	[Serializable]
	public sealed class FurnitureState
	{
		public int Id;
		public FurnitureKind Kind;
		public string DefinitionId;
		public int X;
		public int Z;
		public int Rotation;
		public int PaidPrice;
	}

	public enum FurnitureUndoKind
	{
		Build,
		Move,
		Store,
		Place
	}

	[Serializable]
	public sealed class FurnitureUndoState
	{
		public FurnitureUndoKind Kind;
		public bool HasBefore;
		public FurnitureState Before;
		public FurnitureState After;
	}

	public readonly struct GridCell : IEquatable<GridCell>
	{
		public int X { get; }
		public int Z { get; }

		public GridCell(int x, int z)
		{
			X = x;
			Z = z;
		}

		public bool Equals(GridCell other) => X == other.X && Z == other.Z;
		public override bool Equals(object obj) => obj is GridCell other && Equals(other);
		public override int GetHashCode() => unchecked((X * 397) ^ Z);
		public static bool operator ==(GridCell left, GridCell right) => left.Equals(right);
		public static bool operator !=(GridCell left, GridCell right) => !left.Equals(right);
	}

	public sealed class OfficeGridDefinition
	{
		private static readonly OfficeGridDefinition LegacyDefinition = new(9, 6, new GridCell(4, 0), 0, int.MaxValue, true);

		public int Width { get; }
		public int Depth { get; }
		public GridCell Entrance { get; }
		public int EntranceRotation { get; }
		public int PowerCapacity { get; }
		public bool IsLegacyAndroid { get; }

		public static OfficeGridDefinition LegacyAndroid => LegacyDefinition;

		public OfficeGridDefinition(OfficeContentDefinition office)
			: this(
				office?.Width ?? throw new ArgumentNullException(nameof(office)),
				office.Depth,
				new GridCell(office.EntranceX, office.EntranceZ),
				office.ReservedEntranceRotation,
				office.PowerCapacity,
				false
			)
		{
		}

		public OfficeGridDefinition(int width, int depth, GridCell entrance, int entranceRotation = 0)
			: this(width, depth, entrance, entranceRotation, int.MaxValue, false)
		{
		}

		private OfficeGridDefinition(int width, int depth, GridCell entrance, int entranceRotation, int powerCapacity, bool legacyAndroid)
		{
			if (width <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(width));
			}
			if (depth <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(depth));
			}
			if (entrance.X < 0 || entrance.X >= width || entrance.Z < 0 || entrance.Z >= depth)
			{
				throw new ArgumentOutOfRangeException(nameof(entrance));
			}
			if (entranceRotation < 0 || entranceRotation > 3)
			{
				throw new ArgumentOutOfRangeException(nameof(entranceRotation));
			}
			if (powerCapacity < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(powerCapacity));
			}

			Width = width;
			Depth = depth;
			Entrance = entrance;
			EntranceRotation = entranceRotation;
			PowerCapacity = powerCapacity;
			IsLegacyAndroid = legacyAndroid;
		}

		public bool Contains(int x, int z) => x >= 0 && x < Width && z >= 0 && z < Depth;
	}

	public static class OfficeGrid
	{
		public const int Width = 9;
		public const int AnnexWidth = 3;
		public static int Columns(bool expanded) => Width + (expanded ? AnnexWidth : 0);
		public const int Depth = 6;
		public static (int X, int Z) Entrance => (OfficeGridDefinition.LegacyAndroid.Entrance.X, OfficeGridDefinition.LegacyAndroid.Entrance.Z);

		public static int LegacyPrice(FurnitureKind kind) => kind switch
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

		// Kinds that the catalog-less legacy office knows; later kinds exist only through furniture definitions.
		public static bool IsLegacyKind(FurnitureKind kind) => kind >= FurnitureKind.Desk && kind <= FurnitureKind.ClientCounter;

		// A workplace seats one employee and can be assigned as their desk.
		public static bool IsWorkplace(FurnitureKind kind) => kind is FurnitureKind.Desk or FurnitureKind.DevWorkstation;

		public static bool SupportsClients(FurnitureKind kind) => kind is FurnitureKind.SupportDesk or FurnitureKind.ClientCounter;

		public static (int Width, int Depth) Size(FurnitureKind kind, int rotation)
		{
			if (rotation < 0 || rotation > 3)
			{
				throw new ArgumentOutOfRangeException(nameof(rotation));
			}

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

		public static (int Width, int Depth) Size(FurnitureContentDefinition definition, int rotation)
		{
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			return definition.Footprint.Rotated(rotation);
		}

		public static int Price(FurnitureContentDefinition definition)
		{
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			return definition.Cost;
		}

		public static (int X, int Z) Approach(FurnitureState item)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			(int width, int depth) = Size(item.Kind, item.Rotation);
			return item.Rotation switch
			{
				0 => (item.X, item.Z - 1),
				1 => (item.X - 1, item.Z + depth - 1),
				2 => (item.X + width - 1, item.Z + depth),
				_ => (item.X + width, item.Z)
			};
		}

		public static GridCell? ApproachCell(FurnitureState item, FurnitureContentDefinition definition)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			if (definition.ApproachSide == FurnitureApproachSide.None)
			{
				return null;
			}
			if (definition.ApproachSide != FurnitureApproachSide.South)
			{
				throw new ContentValidationException($"Furniture '{definition.Id}' has an unsupported approach side.");
			}

			(int width, int depth) = Size(definition, item.Rotation);
			return item.Rotation switch
			{
				0 => new GridCell(item.X, item.Z - 1),
				1 => new GridCell(item.X - 1, item.Z + depth - 1),
				2 => new GridCell(item.X + width - 1, item.Z + depth),
				_ => new GridCell(item.X + width, item.Z)
			};
		}

		// Size and approach of a placed or previewed item; content-backed offices use the definition footprint.
		public static (int Width, int Depth, GridCell? Approach) Footprint(
			FurnitureState item,
			FurnitureContentDefinition definition
		)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			if (definition != null)
			{
				(int width, int depth) = Size(definition, item.Rotation);
				return (width, depth, ApproachCell(item, definition));
			}

			(int legacyWidth, int legacyDepth) = Size(item.Kind, item.Rotation);
			(int approachX, int approachZ) = Approach(item);
			GridCell? approach = item.Kind == FurnitureKind.Partition ? null : new GridCell(approachX, approachZ);
			return (legacyWidth, legacyDepth, approach);
		}

		public static bool Covers(FurnitureState item, int x, int z)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			(int width, int depth) = Size(item.Kind, item.Rotation);
			return x >= item.X && z >= item.Z && x - item.X < width && z - item.Z < depth;
		}

		public static bool Covers(FurnitureState item, int x, int z, FurnitureContentDefinition definition)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			(int width, int depth) = Size(definition, item.Rotation);
			return x >= item.X && z >= item.Z && x - item.X < width && z - item.Z < depth;
		}

		public static PlacementIssue Validate(
			IReadOnlyList<FurnitureState> furniture,
			OfficeGridDefinition grid,
			ContentRegistry content
		)
		{
			if (furniture == null)
			{
				throw new ArgumentNullException(nameof(furniture));
			}
			if (grid == null)
			{
				throw new ArgumentNullException(nameof(grid));
			}
			if (content == null)
			{
				throw new ArgumentNullException(nameof(content));
			}

			HashSet<(int X, int Z)> reserved = new();
			HashSet<(int X, int Z)> blocked = new();
			Dictionary<FurnitureState, FurnitureContentDefinition> definitions = new();
			foreach (FurnitureState item in furniture)
			{
				if (item == null || string.IsNullOrWhiteSpace(item.DefinitionId) ||
					!content.TryGetFurniture(item.DefinitionId, out FurnitureContentDefinition definition))
				{
					return PlacementIssue.UnknownDefinition;
				}
				if (item.Rotation < 0 || item.Rotation > 3)
				{
					return PlacementIssue.Outside;
				}

				(int width, int depth) = Size(definition, item.Rotation);
				if (!grid.Contains(item.X, item.Z) || !grid.Contains(item.X + width - 1, item.Z + depth - 1))
				{
					return PlacementIssue.Outside;
				}

				for (int x = item.X; x < item.X + width; x++)
				for (int z = item.Z; z < item.Z + depth; z++)
				{
					if ((x, z) == (grid.Entrance.X, grid.Entrance.Z) || !reserved.Add((x, z)))
					{
						return PlacementIssue.Occupied;
					}

					if (definition.BlocksWalk)
					{
						blocked.Add((x, z));
					}
				}

				definitions.Add(item, definition);
			}

			Dictionary<(int, int), int> reachable = Walk(grid.Entrance, blocked, grid.Width * grid.Depth, grid);
			foreach (KeyValuePair<FurnitureState, FurnitureContentDefinition> entry in definitions)
			{
				GridCell? approach = ApproachCell(entry.Key, entry.Value);
				if (approach.HasValue && !reachable.ContainsKey((approach.Value.X, approach.Value.Z)))
				{
					return PlacementIssue.NoAccess;
				}
			}

			return PlacementIssue.Valid;
		}

		public static PlacementIssue Validate(IReadOnlyList<FurnitureState> furniture, OfficeGridDefinition grid)
		{
			if (furniture == null)
			{
				throw new ArgumentNullException(nameof(furniture));
			}
			if (grid == null)
			{
				throw new ArgumentNullException(nameof(grid));
			}

			HashSet<(int X, int Z)> occupied = new();
			foreach (FurnitureState item in furniture)
			{
				if (item == null || !Enum.IsDefined(typeof(FurnitureKind), item.Kind) || item.Rotation < 0 || item.Rotation > 3)
				{
					return PlacementIssue.Outside;
				}

				(int width, int depth) = Size(item.Kind, item.Rotation);
				if (!grid.Contains(item.X, item.Z) || !grid.Contains(item.X + width - 1, item.Z + depth - 1))
				{
					return PlacementIssue.Outside;
				}

				for (int x = item.X; x < item.X + width; x++)
				for (int z = item.Z; z < item.Z + depth; z++)
				{
					if ((x, z) == (grid.Entrance.X, grid.Entrance.Z) || !occupied.Add((x, z)))
					{
						return PlacementIssue.Occupied;
					}
				}
			}

			Dictionary<(int, int), int> reachable = Walk(grid.Entrance, occupied, grid.Width * grid.Depth, grid);
			return furniture.All(item => item.Kind == FurnitureKind.Partition || reachable.ContainsKey(Approach(item)))
				? PlacementIssue.Valid
				: PlacementIssue.NoAccess;
		}

		public static PlacementIssue Validate(IReadOnlyList<FurnitureState> furniture) => Validate(furniture, false);

		public static PlacementIssue Validate(IReadOnlyList<FurnitureState> furniture, bool expanded)
		{
			HashSet<(int X, int Z)> occupied = new();
			foreach (FurnitureState item in furniture)
			{
				if (!Enum.IsDefined(typeof(FurnitureKind), item.Kind) || item.Rotation < 0 || item.Rotation > 3)
				{
					return PlacementIssue.Outside;
				}

				(int width, int depth) = Size(item.Kind, item.Rotation);
				if (item.X < 0 || item.X > Columns(expanded) - width || (item.X < Width && item.X + width > Width) || item.Z < 0 || item.Z > Depth - depth)
				{
					return PlacementIssue.Outside;
				}

				for (int x = item.X; x < item.X + width; x++)
				for (int z = item.Z; z < item.Z + depth; z++)
				{
					if ((x, z) == Entrance || !occupied.Add((x, z)))
					{
						return PlacementIssue.Occupied;
					}
				}
			}

			Dictionary<(int, int), int> reachable = WalkLegacy(Entrance, occupied, Columns(expanded) * Depth, expanded);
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

		internal static Dictionary<(int, int), int> Nearby(
			FurnitureState origin,
			IReadOnlyList<FurnitureState> furniture,
			int distance,
			OfficeGridDefinition grid,
			ContentRegistry content
		)
		{
			if (origin == null)
			{
				throw new ArgumentNullException(nameof(origin));
			}
			if (furniture == null)
			{
				throw new ArgumentNullException(nameof(furniture));
			}
			if (grid == null)
			{
				throw new ArgumentNullException(nameof(grid));
			}
			if (content == null)
			{
				throw new ArgumentNullException(nameof(content));
			}
			if (string.IsNullOrWhiteSpace(origin.DefinitionId) ||
				!content.TryGetFurniture(origin.DefinitionId, out FurnitureContentDefinition definition))
			{
				return new Dictionary<(int, int), int>();
			}

			GridCell? approach = ApproachCell(origin, definition);
			if (!approach.HasValue || !grid.Contains(approach.Value.X, approach.Value.Z))
			{
				return new Dictionary<(int, int), int>();
			}

			HashSet<(int, int)> blocked = Blocked(furniture, content);
			return Walk(approach.Value, blocked, distance, grid);
		}

		internal static Dictionary<(int, int), int> Nearby(
			FurnitureState origin,
			IReadOnlyList<FurnitureState> furniture,
			int distance,
			bool expanded
		)
		{
			return WalkLegacy(Approach(origin), Occupied(furniture), distance, expanded);
		}

		internal static Dictionary<(int, int), int> Nearby(
			FurnitureState origin,
			IReadOnlyList<FurnitureState> furniture,
			int distance,
			OfficeGridDefinition grid
		)
		{
			if (origin == null)
			{
				throw new ArgumentNullException(nameof(origin));
			}
			if (furniture == null)
			{
				throw new ArgumentNullException(nameof(furniture));
			}
			if (grid == null)
			{
				throw new ArgumentNullException(nameof(grid));
			}

			(int x, int z) approach = Approach(origin);
			return grid.Contains(approach.x, approach.z)
				? Walk(new GridCell(approach.x, approach.z), Occupied(furniture), distance, grid)
				: new Dictionary<(int, int), int>();
		}

		public static IReadOnlyList<(int X, int Z)> Route(FurnitureState item, IReadOnlyList<FurnitureState> layout) => Route(item, layout, false);

		public static IReadOnlyList<(int X, int Z)> Route(FurnitureState item, IReadOnlyList<FurnitureState> layout, bool expanded)
		{
			if (item.Kind == FurnitureKind.Partition)
			{
				return Array.Empty<(int, int)>();
			}

			(int X, int Z) cell = Approach(item);
			Dictionary<(int, int), int> reachable = WalkLegacy(Entrance, Occupied(layout), Columns(expanded) * Depth, expanded);
			if (!reachable.TryGetValue(cell, out int distance))
			{
				return Array.Empty<(int, int)>();
			}

			List<(int, int)> path = new() { cell };
			while (distance > 0)
			{
				(int, int)[] neighbours =
					{ (cell.X - 1, cell.Z), (cell.X + 1, cell.Z), (cell.X, cell.Z - 1), (cell.X, cell.Z + 1) };
				cell = neighbours.First(value => LegacyCanCross(cell, value) && reachable.TryGetValue(value, out int steps) && steps == distance - 1);
				path.Add(cell);
				distance--;
			}

			path.Reverse();
			return path;
		}

		public static IReadOnlyList<(int X, int Z)> Route(
			FurnitureState item,
			IReadOnlyList<FurnitureState> layout,
			OfficeGridDefinition grid
		)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}
			if (layout == null)
			{
				throw new ArgumentNullException(nameof(layout));
			}
			if (grid == null)
			{
				throw new ArgumentNullException(nameof(grid));
			}
			if (item.Kind == FurnitureKind.Partition)
			{
				return Array.Empty<(int, int)>();
			}

			(int X, int Z) cell = Approach(item);
			if (!grid.Contains(cell.X, cell.Z))
			{
				return Array.Empty<(int, int)>();
			}

			Dictionary<(int, int), int> reachable = Walk(grid.Entrance, Occupied(layout), grid.Width * grid.Depth, grid);
			if (!reachable.TryGetValue(cell, out int distance))
			{
				return Array.Empty<(int, int)>();
			}

			List<(int, int)> path = new() { cell };
			while (distance > 0)
			{
				(int, int)[] neighbours =
					{ (cell.Item1 - 1, cell.Item2), (cell.Item1 + 1, cell.Item2), (cell.Item1, cell.Item2 - 1), (cell.Item1, cell.Item2 + 1) };
				cell = neighbours.First(value => reachable.TryGetValue(value, out int steps) && steps == distance - 1);
				path.Add(cell);
				distance--;
			}

			path.Reverse();
			return path;
		}

		public static IReadOnlyList<(int X, int Z)> Route(
			FurnitureState item,
			IReadOnlyList<FurnitureState> layout,
			OfficeGridDefinition grid,
			ContentRegistry content
		)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}
			if (layout == null)
			{
				throw new ArgumentNullException(nameof(layout));
			}
			if (grid == null)
			{
				throw new ArgumentNullException(nameof(grid));
			}
			if (content == null)
			{
				throw new ArgumentNullException(nameof(content));
			}
			if (string.IsNullOrWhiteSpace(item.DefinitionId) ||
				!content.TryGetFurniture(item.DefinitionId, out FurnitureContentDefinition definition))
			{
				return Array.Empty<(int, int)>();
			}

			GridCell? approach = ApproachCell(item, definition);
			if (!approach.HasValue || !grid.Contains(approach.Value.X, approach.Value.Z))
			{
				return Array.Empty<(int, int)>();
			}

			HashSet<(int, int)> blocked = Blocked(layout, content);
			Dictionary<(int, int), int> reachable = Walk(grid.Entrance, blocked, grid.Width * grid.Depth, grid);
			(int X, int Z) destination = (approach.Value.X, approach.Value.Z);
			if (!reachable.TryGetValue(destination, out int distance))
			{
				return Array.Empty<(int, int)>();
			}

			List<(int, int)> path = new() { destination };
			while (distance > 0)
			{
				(int, int)[] neighbours =
					{ (destination.X - 1, destination.Z), (destination.X + 1, destination.Z), (destination.X, destination.Z - 1), (destination.X, destination.Z + 1) };
				destination = neighbours.First(value => reachable.TryGetValue(value, out int steps) && steps == distance - 1);
				path.Add(destination);
				distance--;
			}

			path.Reverse();
			return path;
		}

		private static HashSet<(int, int)> Blocked(
			IReadOnlyList<FurnitureState> furniture,
			ContentRegistry content
		)
		{
			HashSet<(int, int)> blocked = new();
			foreach (FurnitureState item in furniture)
			{
				if (item == null || string.IsNullOrWhiteSpace(item.DefinitionId) ||
					!content.TryGetFurniture(item.DefinitionId, out FurnitureContentDefinition definition) ||
					!definition.BlocksWalk)
				{
					continue;
				}

				(int width, int depth) = Size(definition, item.Rotation);
				for (int x = item.X; x < item.X + width; x++)
				for (int z = item.Z; z < item.Z + depth; z++)
					blocked.Add((x, z));
			}

			return blocked;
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

		private static bool LegacyCanCross((int X, int Z) from, (int X, int Z) to) =>
			(from.X < Width) == (to.X < Width) || from.Z is 2 or 3;

		private static Dictionary<(int, int), int> WalkLegacy((int X, int Z) origin, HashSet<(int, int)> occupied, int limit, bool expanded)
		{
			Dictionary<(int, int), int> distances = new() { [origin] = 0 };
			Queue<(int X, int Z)> pending = new();
			pending.Enqueue(origin);
			while (pending.TryDequeue(out (int X, int Z) cell))
			{
				int next = distances[cell] + 1;
				if (next > limit)
				{
					continue;
				}

				Visit(cell.X + 1, cell.Z);
				Visit(cell.X - 1, cell.Z);
				Visit(cell.X, cell.Z + 1);
				Visit(cell.X, cell.Z - 1);

				void Visit(int x, int z)
				{
					if (x < 0 ||
						x >= Columns(expanded) ||
						!LegacyCanCross(cell, (x, z)) ||
						z < 0 ||
						z >= Depth ||
						occupied.Contains((x, z)) ||
						!distances.TryAdd((x, z), next))
					{
						return;
					}

					pending.Enqueue((x, z));
				}
			}

			return distances;
		}

		private static Dictionary<(int, int), int> Walk(
			GridCell origin,
			HashSet<(int, int)> occupied,
			int limit,
			OfficeGridDefinition grid
		)
		{
			Dictionary<(int, int), int> distances = new() { [(origin.X, origin.Z)] = 0 };
			Queue<GridCell> pending = new();
			pending.Enqueue(origin);
			while (pending.TryDequeue(out GridCell cell))
			{
				int next = distances[(cell.X, cell.Z)] + 1;
				if (next > limit)
				{
					continue;
				}

				Visit(cell.X - 1, cell.Z);
				Visit(cell.X + 1, cell.Z);
				Visit(cell.X, cell.Z - 1);
				Visit(cell.X, cell.Z + 1);

				void Visit(int x, int z)
				{
					if (!grid.Contains(x, z) || occupied.Contains((x, z)) || !distances.TryAdd((x, z), next))
					{
						return;
					}

					pending.Enqueue(new GridCell(x, z));
				}
			}

			return distances;
		}
	}
}