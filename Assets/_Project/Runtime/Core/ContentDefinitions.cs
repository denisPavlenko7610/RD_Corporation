using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace RD.Corporation
{
	public enum FurnitureApproachSide
	{
		None,
		South
	}

	public enum FurnitureCategory
	{
		Work,
		QualityAssurance,
		Comfort,
		Training,
		Infrastructure,
		Decor
	}

	public readonly struct FurnitureFootprint
	{
		public int Width { get; }
		public int Depth { get; }

		public FurnitureFootprint(int width, int depth)
		{
			if (width <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(width));
			}
			if (depth <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(depth));
			}

			Width = width;
			Depth = depth;
		}

		public (int Width, int Depth) Rotated(int rotation)
		{
			if (rotation < 0 || rotation > 3)
			{
				throw new ArgumentOutOfRangeException(nameof(rotation));
			}

			return rotation % 2 == 0 ? (Width, Depth) : (Depth, Width);
		}
	}

	public readonly struct FurnitureCapacity
	{
		public int DeskSlots { get; }
		public int QaSlots { get; }
		public int ComputeCapacity { get; }
		public int ChargeSlots { get; }
		public int PowerDraw { get; }
		public int EquipmentRateBasisPoints { get; }
		public int TrainingSlots { get; }
		public int SupportSlots { get; }

		public FurnitureCapacity(
			int deskSlots,
			int qaSlots,
			int computeCapacity,
			int chargeSlots,
			int powerDraw,
			int equipmentRateBasisPoints,
			int trainingSlots,
			int supportSlots
		)
		{
			DeskSlots = deskSlots;
			QaSlots = qaSlots;
			ComputeCapacity = computeCapacity;
			ChargeSlots = chargeSlots;
			PowerDraw = powerDraw;
			EquipmentRateBasisPoints = equipmentRateBasisPoints;
			TrainingSlots = trainingSlots;
			SupportSlots = supportSlots;
		}
	}

	public enum FurnitureEffectKind
	{
		AdjacencySpeed,
		Comfort,
		QuietZone,
		NoiseShield,
		Synergy,
		ForecastPrecision,
		RestRecovery
	}

	public enum TraitEffectType
	{
		TrainingSpeed,
		QaQuality,
		DesignSpeed,
		QuietZoneSpeed,
		MeetingSynergy,
		CrossRoleSpeed,
		ResearchSpeed,
		Originality,
		ForecastPrecision,
		ProgrammingSpeed,
		FatigueGain
	}

	public enum WorkResourceKind
	{
		None,
		Desk,
		Qa,
		RobotService
	}

	public sealed class OfficeContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }
		public int Width { get; }
		public int Depth { get; }
		public int MoveCost { get; }
		public int MonthlyCost { get; }
		public int Capacity { get; }
		public int MinimumReputation { get; }
		public int PowerCapacity { get; }
		public int EntranceX { get; }
		public int EntranceZ { get; }
		public int ReservedEntranceRotation { get; }

		public OfficeContentDefinition(
			string id,
			string nameKey,
			string minimumEraId,
			bool demo,
			int width,
			int depth,
			int moveCost,
			int monthlyCost,
			int capacity,
			int minimumReputation,
			int powerCapacity,
			int entranceX,
			int entranceZ,
			int reservedEntranceRotation
		)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			Width = width;
			Depth = depth;
			MoveCost = moveCost;
			MonthlyCost = monthlyCost;
			Capacity = capacity;
			MinimumReputation = minimumReputation;
			PowerCapacity = powerCapacity;
			EntranceX = entranceX;
			EntranceZ = entranceZ;
			ReservedEntranceRotation = reservedEntranceRotation;
		}
	}

	public sealed class FurnitureContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public string UnlockEraId => MinimumEraId;
		public bool Demo { get; }
		public FurnitureCategory Category { get; }
		public int Cost { get; }
		public int Width { get; }
		public int Depth { get; }
		public FurnitureFootprint Footprint { get; }
		public FurnitureCapacity Capacity { get; }
		public int DeskSlots { get; }
		public int QaSlots { get; }
		public int ComputeCapacity { get; }
		public int ChargeSlots { get; }
		public int PowerDraw { get; }
		public int EquipmentRateBasisPoints { get; }
		public int TrainingSlots { get; }
		public int SupportSlots { get; }
		public string PrefabId { get; }
		public FurnitureApproachSide ApproachSide { get; }
		public bool BlocksWalk { get; }

		public FurnitureContentDefinition(
			string id,
			string nameKey,
			string minimumEraId,
			bool demo,
			FurnitureCategory category,
			int cost,
			int width,
			int depth,
			int deskSlots,
			int qaSlots,
			int computeCapacity,
			int chargeSlots,
			int powerDraw,
			int equipmentRateBasisPoints,
			int trainingSlots,
			int supportSlots,
			string prefabId,
			FurnitureApproachSide approachSide,
			bool blocksWalk
		)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			Category = category;
			Cost = cost;
			Width = width;
			Depth = depth;
			Footprint = new FurnitureFootprint(width, depth);
			Capacity = new FurnitureCapacity(
				deskSlots,
				qaSlots,
				computeCapacity,
				chargeSlots,
				powerDraw,
				equipmentRateBasisPoints,
				trainingSlots,
				supportSlots
			);
			DeskSlots = deskSlots;
			QaSlots = qaSlots;
			ComputeCapacity = computeCapacity;
			ChargeSlots = chargeSlots;
			PowerDraw = powerDraw;
			EquipmentRateBasisPoints = equipmentRateBasisPoints;
			TrainingSlots = trainingSlots;
			SupportSlots = supportSlots;
			PrefabId = prefabId;
			ApproachSide = approachSide;
			BlocksWalk = blocksWalk;
		}
	}

	public sealed class FurnitureEffectContentDefinition
	{
		public string Id => string.IsNullOrWhiteSpace(FurnitureId) || string.IsNullOrWhiteSpace(TargetId) || string.IsNullOrEmpty(TypeId)
			? string.Empty
			: $"{FurnitureId}:{TypeId}:{TargetId}";
		public string FurnitureId { get; }
		public FurnitureEffectKind Kind { get; }
		public string TypeId => Kind switch
		{
			FurnitureEffectKind.AdjacencySpeed => "adjacency_speed",
			FurnitureEffectKind.Comfort => "comfort",
			FurnitureEffectKind.QuietZone => "quiet_zone",
			FurnitureEffectKind.NoiseShield => "noise_shield",
			FurnitureEffectKind.Synergy => "synergy",
			FurnitureEffectKind.ForecastPrecision => "forecast_precision",
			FurnitureEffectKind.RestRecovery => "rest_recovery",
			_ => string.Empty
		};
		public string TargetId { get; }
		public int RadiusCells { get; }
		public int AmountBasisPoints { get; }

		public FurnitureEffectContentDefinition(
			string furnitureId,
			FurnitureEffectKind kind,
			string targetId,
			int radiusCells,
			int amountBasisPoints
		)
		{
			FurnitureId = furnitureId;
			Kind = kind;
			TargetId = targetId;
			RadiusCells = radiusCells;
			AmountBasisPoints = amountBasisPoints;
		}
	}

	public sealed class StartingFurnitureContentDefinition
	{
		public int InstanceId { get; }
		public string FurnitureId { get; }
		public int X { get; }
		public int Z { get; }
		public int Rotation { get; }
		public int PaidCost { get; }

		public StartingFurnitureContentDefinition(int instanceId, string furnitureId, int x, int z, int rotation, int paidCost)
		{
			InstanceId = instanceId;
			FurnitureId = furnitureId;
			X = x;
			Z = z;
			Rotation = rotation;
			PaidCost = paidCost;
		}
	}

	public sealed class StartingEmployeeContentDefinition
	{
		public int InstanceId { get; }
		public string RoleId { get; }
		public int DeskInstanceId { get; }
		public int SkillLevel { get; }
		public int Salary { get; }
		public int Motivation { get; }
		public int Fatigue { get; }
		public string TraitId { get; }

		public StartingEmployeeContentDefinition(
			int instanceId,
			string roleId,
			int deskInstanceId,
			int skillLevel,
			int salary,
			int motivation,
			int fatigue,
			string traitId
		)
		{
			InstanceId = instanceId;
			RoleId = roleId;
			DeskInstanceId = deskInstanceId;
			SkillLevel = skillLevel;
			Salary = salary;
			Motivation = motivation;
			Fatigue = fatigue;
			TraitId = traitId;
		}
	}

	public sealed class RoleContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }
		public int BaseSalary { get; }
		public int HireCost { get; }
		public int DesignBasisPoints { get; }
		public int ProgrammingBasisPoints { get; }
		public int ArtBasisPoints { get; }
		public int QaBasisPoints { get; }
		public int SupportBasisPoints { get; }
		public int MarketingBasisPoints { get; }
		public int BuildBasisPoints { get; }
		public int ResearchBasisPoints { get; }

		public RoleContentDefinition(
			string id,
			string nameKey,
			string minimumEraId,
			bool demo,
			int baseSalary,
			int hireCost,
			int designBasisPoints,
			int programmingBasisPoints,
			int artBasisPoints,
			int qaBasisPoints,
			int supportBasisPoints,
			int marketingBasisPoints,
			int buildBasisPoints,
			int researchBasisPoints
		)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			BaseSalary = baseSalary;
			HireCost = hireCost;
			DesignBasisPoints = designBasisPoints;
			ProgrammingBasisPoints = programmingBasisPoints;
			ArtBasisPoints = artBasisPoints;
			QaBasisPoints = qaBasisPoints;
			SupportBasisPoints = supportBasisPoints;
			MarketingBasisPoints = marketingBasisPoints;
			BuildBasisPoints = buildBasisPoints;
			ResearchBasisPoints = researchBasisPoints;
		}

		public int WorkRateBasisPoints(string workPackageId) => workPackageId switch
		{
			"design" => DesignBasisPoints,
			"programming" => ProgrammingBasisPoints,
			"art" => ArtBasisPoints,
			"qa" => QaBasisPoints,
			"support" => SupportBasisPoints,
			"marketing" => MarketingBasisPoints,
			"build" => BuildBasisPoints,
			"research" => ResearchBasisPoints,
			_ => throw new ArgumentOutOfRangeException(nameof(workPackageId))
		};
	}

	public sealed class WorkPackageContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public WorkResourceKind RequiredResource { get; }
		public bool HumanRequired { get; }

		public WorkPackageContentDefinition(string id, string nameKey, WorkResourceKind requiredResource, bool humanRequired)
		{
			Id = id;
			NameKey = nameKey;
			RequiredResource = requiredResource;
			HumanRequired = humanRequired;
		}
	}

	public sealed class BalanceContentDefinition
	{
		public string Id { get; }
		public long Value { get; }
		public string Unit { get; }
		public string Source { get; }

		public BalanceContentDefinition(string id, long value, string unit, string source)
		{
			Id = id;
			Value = value;
			Unit = unit;
			Source = source;
		}
	}

	public sealed class EmployeeNameContentDefinition
	{
		public string Id { get; }
		public string Name { get; }
		public string NameKind { get; }

		public EmployeeNameContentDefinition(string id, string name, string nameKind)
		{
			Id = id;
			Name = name;
			NameKind = nameKind;
		}
	}

	public sealed class TraitContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }
		public TraitEffectType EffectType { get; }
		public int AmountBasisPoints { get; }

		public TraitContentDefinition(string id, string nameKey, string minimumEraId, bool demo, TraitEffectType effectType,
			int amountBasisPoints)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			EffectType = effectType;
			AmountBasisPoints = amountBasisPoints;
		}
	}

	public sealed class ContentValidationException : InvalidOperationException
	{
		public ContentValidationException(string message) : base(message) { }
	}

	public sealed class ContentRegistry
	{
		private readonly IReadOnlyDictionary<string, OfficeContentDefinition> _officesById;
		private readonly IReadOnlyDictionary<string, FurnitureContentDefinition> _furnitureById;
		private readonly IReadOnlyDictionary<string, FurnitureEffectContentDefinition> _effectsById;
		private readonly IReadOnlyDictionary<string, RoleContentDefinition> _rolesById;
		private readonly IReadOnlyDictionary<string, WorkPackageContentDefinition> _workPackagesById;
		private readonly IReadOnlyDictionary<string, BalanceContentDefinition> _balanceById;
		private readonly IReadOnlyDictionary<string, TraitContentDefinition> _traitsById;

		public IReadOnlyList<OfficeContentDefinition> Offices { get; }
		public IReadOnlyList<FurnitureContentDefinition> Furniture { get; }
		public IReadOnlyList<FurnitureContentDefinition> DemoFurniture { get; }
		public IReadOnlyList<FurnitureEffectContentDefinition> FurnitureEffects { get; }
		public IReadOnlyList<StartingFurnitureContentDefinition> StartingFurniture { get; }
		public IReadOnlyList<StartingEmployeeContentDefinition> StartingEmployees { get; }
		public IReadOnlyList<RoleContentDefinition> Roles { get; }
		public IReadOnlyList<RoleContentDefinition> DemoRoles { get; }
		public IReadOnlyList<WorkPackageContentDefinition> WorkPackages { get; }
		public IReadOnlyList<BalanceContentDefinition> Balance { get; }
		public IReadOnlyList<EmployeeNameContentDefinition> EmployeeNames { get; }
		public IReadOnlyList<TraitContentDefinition> Traits { get; }
		public IReadOnlyList<TraitContentDefinition> DemoTraits { get; }
		public GameDesignCatalog GameDesign { get; }
		public IReadOnlyList<EraContentDefinition> Eras { get; }

		public ContentRegistry(
			IEnumerable<OfficeContentDefinition> offices,
			IEnumerable<FurnitureContentDefinition> furniture,
			IEnumerable<FurnitureEffectContentDefinition> furnitureEffects,
			IEnumerable<StartingFurnitureContentDefinition> startingFurniture,
			IEnumerable<StartingEmployeeContentDefinition> startingEmployees,
			IEnumerable<WorkPackageContentDefinition> workPackages,
			IEnumerable<BalanceContentDefinition> balance,
			IEnumerable<EmployeeNameContentDefinition> employeeNames = null,
			IEnumerable<RoleContentDefinition> roles = null,
			IEnumerable<TraitContentDefinition> traits = null,
			GameDesignCatalog gameDesign = null,
			IEnumerable<EraContentDefinition> eras = null
		)
		{
			Offices = CopyWithUniqueIds(offices, "offices", item => item.Id);
			Furniture = CopyWithUniqueIds(furniture, "furniture", item => item.Id);
			DemoFurniture = Array.AsReadOnly(Furniture.Where(item => item.Demo).ToArray());
			FurnitureEffects = CopyWithUniqueIds(furnitureEffects, "furniture_effects", item => item.Id);
			StartingFurniture = CopyWithUniqueIds(startingFurniture, "starting_furniture", item =>
				item.InstanceId > 0 ? item.InstanceId.ToString(CultureInfo.InvariantCulture) : string.Empty);
			StartingEmployees = CopyWithUniqueIds(startingEmployees, "starting_employees", item =>
				item.InstanceId > 0 ? item.InstanceId.ToString(CultureInfo.InvariantCulture) : string.Empty);
			Roles = CopyWithUniqueIds(roles ?? Array.Empty<RoleContentDefinition>(), "roles", item => item.Id);
			DemoRoles = Array.AsReadOnly(Roles.Where(item => item.Demo).ToArray());
			WorkPackages = CopyWithUniqueIds(workPackages, "work_packages", item => item.Id);
			Balance = CopyWithUniqueIds(balance, "balance", item => item.Id);
			EmployeeNames = CopyWithUniqueIds(employeeNames ?? Array.Empty<EmployeeNameContentDefinition>(), "employee_names", item => item.Id);
			Traits = CopyWithUniqueIds(traits ?? Array.Empty<TraitContentDefinition>(), "traits", item => item.Id);
			DemoTraits = Array.AsReadOnly(Traits.Where(item => item.Demo).ToArray());
			GameDesign = gameDesign;
			Eras = Array.AsReadOnly(CopyWithUniqueIds(eras ?? Array.Empty<EraContentDefinition>(), "eras", item => item.Id)
				.OrderBy(item => item.StartWeek).ToArray());
			if (Eras.Count > 0 && (Eras[0].StartWeek != 1 || Eras.Any(item => string.IsNullOrWhiteSpace(item.NameKey)) ||
				Eras.Select(item => item.StartWeek).Distinct().Count() != Eras.Count))
			{
				throw new ContentValidationException("The eras table must start at week 1 and use named, unique start weeks.");
			}
			if (EmployeeNames.Any(item => string.IsNullOrWhiteSpace(item.Name) ||
				item.NameKind is not ("given" or "family")))
			{
				throw new ContentValidationException("The employee_names table contains an invalid name or name_kind.");
			}
			if (Roles.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || string.IsNullOrWhiteSpace(item.MinimumEraId) ||
				item.BaseSalary < 0 || item.HireCost < 0 || item.DesignBasisPoints is < 0 or > 20000 ||
				item.ProgrammingBasisPoints is < 0 or > 20000 || item.ArtBasisPoints is < 0 or > 20000 ||
				item.QaBasisPoints is < 0 or > 20000 || item.SupportBasisPoints is < 0 or > 20000 ||
				item.MarketingBasisPoints is < 0 or > 20000 || item.BuildBasisPoints is < 0 or > 20000 ||
				item.ResearchBasisPoints is < 0 or > 20000))
			{
				throw new ContentValidationException("The roles table contains invalid metadata or work-rate basis points.");
			}
			if (Traits.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || string.IsNullOrWhiteSpace(item.MinimumEraId) ||
				!Enum.IsDefined(typeof(TraitEffectType), item.EffectType) || item.AmountBasisPoints is <= -10000 or > 20000))
			{
				throw new ContentValidationException("The traits table contains invalid metadata or effect values.");
			}
			if (Traits.Count > 0 && StartingEmployees.Any(item => !Traits.Any(trait => trait.Id == item.TraitId)))
			{
				throw new ContentValidationException("The starting_employees table references an unknown trait.");
			}

			_officesById = new ReadOnlyDictionary<string, OfficeContentDefinition>(Offices.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
			_furnitureById = new ReadOnlyDictionary<string, FurnitureContentDefinition>(Furniture.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
			_effectsById = new ReadOnlyDictionary<string, FurnitureEffectContentDefinition>(FurnitureEffects.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
			_workPackagesById = new ReadOnlyDictionary<string, WorkPackageContentDefinition>(WorkPackages.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
			_balanceById = new ReadOnlyDictionary<string, BalanceContentDefinition>(Balance.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
			_traitsById = new ReadOnlyDictionary<string, TraitContentDefinition>(Traits.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
			_rolesById = new ReadOnlyDictionary<string, RoleContentDefinition>(Roles.ToDictionary(item => item.Id,
				StringComparer.Ordinal));
		}

		public bool TryGetOffice(string id, out OfficeContentDefinition definition) => _officesById.TryGetValue(id, out definition);
		public bool TryGetFurniture(string id, out FurnitureContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _furnitureById.TryGetValue(id, out definition);
		}
		public bool TryGetFurnitureEffect(string id, out FurnitureEffectContentDefinition definition) => _effectsById.TryGetValue(id, out definition);
		public bool TryGetRole(string id, out RoleContentDefinition definition) => _rolesById.TryGetValue(id, out definition);
		public bool TryGetWorkPackage(string id, out WorkPackageContentDefinition definition) => _workPackagesById.TryGetValue(id, out definition);
		public bool TryGetBalance(string id, out BalanceContentDefinition definition) => _balanceById.TryGetValue(id, out definition);
		public bool TryGetTrait(string id, out TraitContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _traitsById.TryGetValue(id, out definition);
		}

		private static IReadOnlyList<T> CopyWithUniqueIds<T>(IEnumerable<T> source, string table, Func<T, string> getId)
			where T : class
		{
			if (source == null)
			{
				throw new ContentValidationException($"The '{table}' content table is missing.");
			}

			List<T> copy = source.ToList();
			Dictionary<string, int> firstIndexById = new(StringComparer.Ordinal);
			for (int index = 0; index < copy.Count; index++)
			{
				T item = copy[index];
				if (item == null)
				{
					throw new ContentValidationException($"The '{table}' table contains a null record at row {index + 2}.");
				}

				string id = getId(item);
				if (string.IsNullOrWhiteSpace(id))
				{
					throw new ContentValidationException($"The '{table}' table has a missing ID at row {index + 2}.");
				}

				if (firstIndexById.TryGetValue(id, out int firstIndex))
				{
					throw new ContentValidationException($"The '{table}' table has duplicate ID '{id}' at rows {firstIndex + 2} and {index + 2}.");
				}

				firstIndexById.Add(id, index);
			}

			return Array.AsReadOnly(copy.ToArray());
		}
	}
}