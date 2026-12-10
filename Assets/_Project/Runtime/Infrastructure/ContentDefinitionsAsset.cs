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

		public ContentRegistry CreateRegistry()
		{
			return new ContentRegistry(
				(_offices ?? Array.Empty<OfficeContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_furniture ?? Array.Empty<FurnitureContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_furnitureEffects ?? Array.Empty<FurnitureEffectContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_startingFurniture ?? Array.Empty<StartingFurnitureContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_startingEmployees ?? Array.Empty<StartingEmployeeContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_workPackages ?? Array.Empty<WorkPackageContentData>()).Select(item => item == null ? null : item.ToDefinition()),
				(_balance ?? Array.Empty<BalanceContentData>()).Select(item => item == null ? null : item.ToDefinition())
			);
		}

		public ContentRegistry Validate()
		{
			if (_offices == null || _offices.Length == 0 || _furniture == null || _furniture.Length == 0 ||
				_furnitureEffects == null || _furnitureEffects.Length == 0 || _startingFurniture == null || _startingFurniture.Length == 0 ||
				_startingEmployees == null || _startingEmployees.Length == 0 || _workPackages == null || _workPackages.Length == 0 ||
				_balance == null || _balance.Length == 0)
				throw new ContentValidationException("The content asset is missing one or more required definition tables.");

			if (_furniture.Any(item => item != null && !Enum.IsDefined(typeof(FurnitureApproachSide), item.ApproachSide)))
				throw new ContentValidationException("The furniture table contains an unknown approach_side value.");

			if (_furnitureEffects.Any(item => item != null && !Enum.IsDefined(typeof(FurnitureEffectKind), item.Kind)))
				throw new ContentValidationException("The furniture_effects table contains an unknown effect_type value.");

			if (_workPackages.Any(item => item != null && !Enum.IsDefined(typeof(WorkResourceKind), item.RequiredResource)))
				throw new ContentValidationException("The work_packages table contains an unknown required_resource value.");

			return CreateRegistry();
		}

		public void ReplaceContents(
			OfficeContentData[] offices,
			FurnitureContentData[] furniture,
			FurnitureEffectContentData[] furnitureEffects,
			StartingFurnitureContentData[] startingFurniture,
			StartingEmployeeContentData[] startingEmployees,
			WorkPackageContentData[] workPackages,
			BalanceContentData[] balance
		)
		{
			_offices = offices?.ToArray() ?? throw new ArgumentNullException(nameof(offices));
			_furniture = furniture?.ToArray() ?? throw new ArgumentNullException(nameof(furniture));
			_furnitureEffects = furnitureEffects?.ToArray() ?? throw new ArgumentNullException(nameof(furnitureEffects));
			_startingFurniture = startingFurniture?.ToArray() ?? throw new ArgumentNullException(nameof(startingFurniture));
			_startingEmployees = startingEmployees?.ToArray() ?? throw new ArgumentNullException(nameof(startingEmployees));
			_workPackages = workPackages?.ToArray() ?? throw new ArgumentNullException(nameof(workPackages));
			_balance = balance?.ToArray() ?? throw new ArgumentNullException(nameof(balance));
		}

		public static ContentRegistry LoadRegistry()
		{
			ContentDefinitionsAsset asset = Resources.Load<ContentDefinitionsAsset>(ResourceName);
			if (asset == null)
				throw new InvalidOperationException($"The '{ResourceName}' resource is missing.");

			return asset.Validate();
		}

		private void OnValidate()
		{
			if ((_offices == null || _offices.Length == 0) && (_furniture == null || _furniture.Length == 0) &&
				(_furnitureEffects == null || _furnitureEffects.Length == 0) &&
				(_startingFurniture == null || _startingFurniture.Length == 0) &&
				(_startingEmployees == null || _startingEmployees.Length == 0) &&
				(_workPackages == null || _workPackages.Length == 0) && (_balance == null || _balance.Length == 0))
				return;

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

		public FurnitureContentDefinition ToDefinition() => new(Id, NameKey, MinimumEraId, Demo, Cost, Width, Depth, DeskSlots,
			QaSlots, ComputeCapacity, ChargeSlots, PowerDraw, EquipmentRateBasisPoints, TrainingSlots, SupportSlots, PrefabId,
			ApproachSide, BlocksWalk);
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
}