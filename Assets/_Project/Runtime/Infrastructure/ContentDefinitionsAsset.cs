using System;
using System.Linq;
using UnityEngine;

namespace RD.Corporation
{
	[CreateAssetMenu(menuName = "RD Corporation/Content Definitions", fileName = "ContentDefinitions")]
	public sealed class ContentDefinitionsAsset : ScriptableObject
	{
		private const string ResourceName = "ContentDefinitions";

		[SerializeField] private OfficeContentData[] _offices = Array.Empty<OfficeContentData>();
		[SerializeField] private FurnitureContentData[] _furniture = Array.Empty<FurnitureContentData>();
		[SerializeField] private FurnitureEffectContentData[] _furnitureEffects = Array.Empty<FurnitureEffectContentData>();
		[SerializeField] private StartingFurnitureContentData[] _startingFurniture = Array.Empty<StartingFurnitureContentData>();
		[SerializeField] private StartingEmployeeContentData[] _startingEmployees = Array.Empty<StartingEmployeeContentData>();
		[SerializeField] private WorkPackageContentData[] _workPackages = Array.Empty<WorkPackageContentData>();
		[SerializeField] private BalanceContentData[] _balance = Array.Empty<BalanceContentData>();
		[SerializeField] private EmployeeNameContentData[] _employeeNames = Array.Empty<EmployeeNameContentData>();
		[SerializeField] private RoleContentData[] _roles = Array.Empty<RoleContentData>();
		[SerializeField] private TraitContentData[] _traits = Array.Empty<TraitContentData>();
		[SerializeField] private GenreContentData[] _genres = Array.Empty<GenreContentData>();
		[SerializeField] private TopicContentData[] _topics = Array.Empty<TopicContentData>();
		[SerializeField] private AudienceContentData[] _audiences = Array.Empty<AudienceContentData>();
		[SerializeField] private PlatformContentData[] _platforms = Array.Empty<PlatformContentData>();
		[SerializeField] private ProjectSizeContentData[] _projectSizes = Array.Empty<ProjectSizeContentData>();
		[SerializeField] private EraContentData[] _eras = Array.Empty<EraContentData>();

		public ContentRegistry CreateRegistry()
		{
			return new ContentRegistry(
				(_offices ?? Array.Empty<OfficeContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_furniture ?? Array.Empty<FurnitureContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_furnitureEffects ?? Array.Empty<FurnitureEffectContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_startingFurniture ?? Array.Empty<StartingFurnitureContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_startingEmployees ?? Array.Empty<StartingEmployeeContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_workPackages ?? Array.Empty<WorkPackageContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_balance ?? Array.Empty<BalanceContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_employeeNames ?? Array.Empty<EmployeeNameContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_roles ?? Array.Empty<RoleContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_traits ?? Array.Empty<TraitContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				new GameDesignCatalog(
					(_genres ?? Array.Empty<GenreContentData>()).Select(item => item == null ? null : item.ToDefinition()),
					(_topics ?? Array.Empty<TopicContentData>()).Select(item => item == null ? null : item.ToDefinition()),
					(_audiences ?? Array.Empty<AudienceContentData>()).Select(item => item == null ? null : item.ToDefinition()),
					(_platforms ?? Array.Empty<PlatformContentData>()).Select(item => item == null ? null : item.ToDefinition()),
					(_projectSizes ?? Array.Empty<ProjectSizeContentData>()).Select(item => item == null ? null : item.ToDefinition())
				),
				(_eras ?? Array.Empty<EraContentData>()).Select(item => item == null ? null : item.ToDefinition())
			);
		}

		public ContentRegistry Validate()
		{
			if (_offices == null || _offices.Length == 0 || _furniture == null || _furniture.Length == 0 ||
				_furnitureEffects == null || _furnitureEffects.Length == 0 || _startingFurniture == null || _startingFurniture.Length == 0 ||
				_startingEmployees == null || _startingEmployees.Length == 0 || _workPackages == null || _workPackages.Length == 0 ||
				_balance == null || _balance.Length == 0 || _employeeNames == null || _employeeNames.Length == 0 ||
				_traits == null || _traits.Length == 0 || _genres == null || _genres.Length == 0 || _topics == null || _topics.Length == 0 ||
				_audiences == null || _audiences.Length == 0 || _platforms == null || _platforms.Length == 0 ||
				_projectSizes == null || _projectSizes.Length == 0)
			{
				throw new ContentValidationException("The content asset is missing one or more required definition tables.");
			}

			if (_furniture.Any(item => item != null && !Enum.IsDefined(typeof(FurnitureApproachSide), item.ApproachSide)))
			{
				throw new ContentValidationException("The furniture table contains an unknown approach_side value.");
			}

			if (_furniture.Any(item => item != null && !Enum.IsDefined(typeof(FurnitureCategory), item.Category)))
			{
				throw new ContentValidationException("The furniture table contains an unknown category value.");
			}

			if (_furniture.Count(item => item != null && item.Demo) != 10)
			{
				throw new ContentValidationException("The demo furniture catalog must contain exactly 10 records.");
			}

			if (_traits.Count(item => item != null && item.Demo) != 6)
			{
				throw new ContentValidationException("The demo trait catalog must contain exactly 6 records.");
			}

			if (_furniture.Any(item => item != null && (item.Cost < 0 || item.Width <= 0 || item.Depth <= 0 ||
				item.DeskSlots < 0 || item.QaSlots < 0 || item.ComputeCapacity < 0 || item.ChargeSlots < 0 ||
				item.PowerDraw < 0 || item.EquipmentRateBasisPoints < 0 || item.TrainingSlots < 0 || item.SupportSlots < 0 ||
				string.IsNullOrWhiteSpace(item.MinimumEraId) || string.IsNullOrWhiteSpace(item.PrefabId))))
			{
				throw new ContentValidationException("The furniture table contains invalid footprint, capacity, price or unlock data.");
			}

			if (_furnitureEffects.Any(item => item != null && !Enum.IsDefined(typeof(FurnitureEffectKind), item.Kind)))
			{
				throw new ContentValidationException("The furniture_effects table contains an unknown effect_type value.");
			}

			if (_workPackages.Any(item => item != null && !Enum.IsDefined(typeof(WorkResourceKind), item.RequiredResource)))
			{
				throw new ContentValidationException("The work_packages table contains an unknown required_resource value.");
			}

			return CreateRegistry();
		}

		public void ReplaceContents(
			OfficeContentData[] offices,
			FurnitureContentData[] furniture,
			FurnitureEffectContentData[] furnitureEffects,
			StartingFurnitureContentData[] startingFurniture,
			StartingEmployeeContentData[] startingEmployees,
			WorkPackageContentData[] workPackages,
			BalanceContentData[] balance,
			EmployeeNameContentData[] employeeNames = null,
			RoleContentData[] roles = null,
			TraitContentData[] traits = null,
			GenreContentData[] genres = null,
			TopicContentData[] topics = null,
			AudienceContentData[] audiences = null,
			PlatformContentData[] platforms = null,
			ProjectSizeContentData[] projectSizes = null,
			EraContentData[] eras = null
		)
		{
			_offices = offices?.ToArray() ?? throw new ArgumentNullException(nameof(offices));
			_furniture = furniture?.ToArray() ?? throw new ArgumentNullException(nameof(furniture));
			_furnitureEffects = furnitureEffects?.ToArray() ?? throw new ArgumentNullException(nameof(furnitureEffects));
			_startingFurniture = startingFurniture?.ToArray() ?? throw new ArgumentNullException(nameof(startingFurniture));
			_startingEmployees = startingEmployees?.ToArray() ?? throw new ArgumentNullException(nameof(startingEmployees));
			_workPackages = workPackages?.ToArray() ?? throw new ArgumentNullException(nameof(workPackages));
			_balance = balance?.ToArray() ?? throw new ArgumentNullException(nameof(balance));
			_employeeNames = employeeNames?.ToArray() ?? Array.Empty<EmployeeNameContentData>();
			_roles = roles?.ToArray() ?? Array.Empty<RoleContentData>();
			_traits = traits?.ToArray() ?? Array.Empty<TraitContentData>();
			_genres = genres?.ToArray() ?? Array.Empty<GenreContentData>();
			_topics = topics?.ToArray() ?? Array.Empty<TopicContentData>();
			_audiences = audiences?.ToArray() ?? Array.Empty<AudienceContentData>();
			_platforms = platforms?.ToArray() ?? Array.Empty<PlatformContentData>();
			_projectSizes = projectSizes?.ToArray() ?? Array.Empty<ProjectSizeContentData>();
			_eras = eras?.ToArray() ?? Array.Empty<EraContentData>();
		}

		public static ContentRegistry LoadRegistry()
		{
			ContentDefinitionsAsset asset = Resources.Load<ContentDefinitionsAsset>(ResourceName);
			if (asset == null)
			{
				throw new InvalidOperationException($"The '{ResourceName}' resource is missing.");
			}

			return asset.Validate();
		}

		private void OnValidate()
		{
			if ((_offices == null || _offices.Length == 0) && (_furniture == null || _furniture.Length == 0) &&
				(_furnitureEffects == null || _furnitureEffects.Length == 0) &&
				(_startingFurniture == null || _startingFurniture.Length == 0) &&
				(_startingEmployees == null || _startingEmployees.Length == 0) &&
				(_workPackages == null || _workPackages.Length == 0) && (_balance == null || _balance.Length == 0) &&
				(_employeeNames == null || _employeeNames.Length == 0) && (_traits == null || _traits.Length == 0) &&
				(_genres == null || _genres.Length == 0) && (_topics == null || _topics.Length == 0) &&
				(_audiences == null || _audiences.Length == 0) && (_platforms == null || _platforms.Length == 0) &&
				(_projectSizes == null || _projectSizes.Length == 0))
			{
				return;
			}

			try
			{
				Validate();
			}
			catch (ContentValidationException exception)
			{
				Debug.LogError($"Invalid content definitions in '{name}': {exception.Message}", this);
			}
		}
	}

	[Serializable]
	public sealed class EraContentData
	{
		public string Id;
		public string NameKey;
		public int StartWeek;

		public EraContentDefinition ToDefinition() => new(Id, NameKey, StartWeek);
	}

	[Serializable]
	public sealed class OfficeContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public int Width;
		public int Depth;
		public int MoveCost;
		public int MonthlyCost;
		public int Capacity;
		public int MinimumReputation;
		public int PowerCapacity;
		public int EntranceX;
		public int EntranceZ;
		public int ReservedEntranceRotation;

		public OfficeContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo, Width, Depth, MoveCost,
			MonthlyCost, Capacity, MinimumReputation, PowerCapacity, EntranceX, EntranceZ, ReservedEntranceRotation);
	}

	[Serializable]
	public sealed class FurnitureContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public FurnitureCategory Category;
		public int Cost;
		public int Width;
		public int Depth;
		public int DeskSlots;
		public int QaSlots;
		public int ComputeCapacity;
		public int ChargeSlots;
		public int PowerDraw;
		public int EquipmentRateBasisPoints;
		public int TrainingSlots;
		public int SupportSlots;
		public string PrefabId;
		public FurnitureApproachSide ApproachSide;
		public bool BlocksWalk;

		public FurnitureContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo, Category, Cost, Width, Depth,
			DeskSlots, QaSlots, ComputeCapacity, ChargeSlots, PowerDraw, EquipmentRateBasisPoints, TrainingSlots, SupportSlots,
			PrefabId, ApproachSide, BlocksWalk);
	}

	[Serializable]
	public sealed class FurnitureEffectContentData
	{
		public string FurnitureId;
		public FurnitureEffectKind Kind;
		public string TargetId;
		public int RadiusCells;
		public int AmountBasisPoints;

		public FurnitureEffectContentDefinition ToDefinition() => new(FurnitureId, Kind, TargetId, RadiusCells,
			AmountBasisPoints);
	}

	[Serializable]
	public sealed class StartingFurnitureContentData
	{
		public int InstanceId;
		public string FurnitureId;
		public int X;
		public int Z;
		public int Rotation;
		public int PaidCost;

		public StartingFurnitureContentDefinition ToDefinition() => new(InstanceId, FurnitureId, X, Z, Rotation, PaidCost);
	}

	[Serializable]
	public sealed class StartingEmployeeContentData
	{
		public int InstanceId;
		public string RoleId;
		public int DeskInstanceId;
		public int SkillLevel;
		public int Salary;
		public int Motivation;
		public int Fatigue;
		public string TraitId;

		public StartingEmployeeContentDefinition ToDefinition() => new(InstanceId, RoleId, DeskInstanceId, SkillLevel, Salary,
			Motivation, Fatigue, TraitId);
	}

	[Serializable]
	public sealed class WorkPackageContentData
	{
		public string Id;
		public string NameKey;
		public WorkResourceKind RequiredResource;
		public bool HumanRequired;

		public WorkPackageContentDefinition ToDefinition() => new(Id, NameKey, RequiredResource, HumanRequired);
	}

	[Serializable]
	public sealed class BalanceContentData
	{
		public string Id;
		public long Value;
		public string Unit;
		public string Source;

		public BalanceContentDefinition ToDefinition() => new(Id, Value, Unit, Source);
	}

	[Serializable]
	public sealed class EmployeeNameContentData
	{
		public string Id;
		public string Name;
		public string NameKind;

		public EmployeeNameContentDefinition ToDefinition() => new(Id, Name, NameKind);
	}

	[Serializable]
	public sealed class RoleContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public int BaseSalary;
		public int HireCost;
		public int DesignBasisPoints;
		public int ProgrammingBasisPoints;
		public int ArtBasisPoints;
		public int QaBasisPoints;
		public int SupportBasisPoints;
		public int MarketingBasisPoints;
		public int BuildBasisPoints;
		public int ResearchBasisPoints;

		public RoleContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo, BaseSalary, HireCost,
			DesignBasisPoints, ProgrammingBasisPoints, ArtBasisPoints, QaBasisPoints, SupportBasisPoints,
			MarketingBasisPoints, BuildBasisPoints, ResearchBasisPoints);
	}

	[Serializable]
	public sealed class TraitContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public TraitEffectType EffectType;
		public int AmountBasisPoints;

		public TraitContentDefinition ToDefinition() =>
			new(Id, NameKey, MinimumEraId, Demo, EffectType, AmountBasisPoints);
	}

	[Serializable]
	public sealed class GenreContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public int DemandBasisPoints;
		public int GameplayPriority;
		public int TechnologyPriority;
		public int PresentationPriority;

		public GenreContentDefinition ToDefinition() =>
			new(Id, NameKey, MinimumEraId, Demo, DemandBasisPoints, GameplayPriority, TechnologyPriority, PresentationPriority);
	}

	[Serializable]
	public sealed class TopicContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;

		public TopicContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo);
	}

	[Serializable]
	public sealed class AudienceContentData
	{
		public string Id;
		public string NameKey;
		public int DemandBasisPoints;
		public int QualitySensitivityBasisPoints;
		public int PriceSensitivityBasisPoints;
		public int OriginalitySensitivityBasisPoints;
		public int TrustSensitivityBasisPoints;

		public AudienceContentDefinition ToDefinition() => new(Id, NameKey, DemandBasisPoints, QualitySensitivityBasisPoints,
			PriceSensitivityBasisPoints, OriginalitySensitivityBasisPoints, TrustSensitivityBasisPoints);
	}

	[Serializable]
	public sealed class PlatformContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public int WeeklyDemand;
		public int CommissionBasisPoints;
		public int LicenseCost;
		public int CoreFitBasisPoints;
		public int CasualFitBasisPoints;
		public int FamilyFitBasisPoints;
		public int MinimumUnlockedCompatibleModules;
		public int SupportWeeks;
		public string RequiredTechId;

		public PlatformContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo, WeeklyDemand,
			CommissionBasisPoints, LicenseCost, CoreFitBasisPoints, CasualFitBasisPoints, FamilyFitBasisPoints,
			MinimumUnlockedCompatibleModules, SupportWeeks, RequiredTechId);
	}

	[Serializable]
	public sealed class ProjectSizeContentData
	{
		public string Id;
		public string NameKey;
		public string MinimumEraId;
		public bool Demo;
		public int DesignWorkUnits;
		public int ProductionWorkUnits;
		public int QaWorkUnits;
		public int UpfrontCost;
		public int DefaultPrice;
		public int MinimumTeam;
		public int RecommendedMaximumTeam;
		public int LifetimeWeeks;
		public int ProgrammingShareBasisPoints;

		public ProjectSizeContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo, DesignWorkUnits,
			ProductionWorkUnits, QaWorkUnits, UpfrontCost, DefaultPrice, MinimumTeam, RecommendedMaximumTeam, LifetimeWeeks,
			ProgrammingShareBasisPoints);
	}
}