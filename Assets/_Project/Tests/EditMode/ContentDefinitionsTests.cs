using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RD.Corporation.Editor;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class ContentDefinitionsTests
	{
		[Test]
		public void ImportedContentRegistryMatchesManifestAndUsesStableIds()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string manifestPath = Path.Combine(projectRoot, "GameData", "manifest.csv");
			Dictionary<string, int> rowCounts = File.ReadAllLines(manifestPath).Skip(1)
				.Select(line => line.Split(','))
				.ToDictionary(fields => fields[0], fields => int.Parse(fields[1], CultureInfo.InvariantCulture));

			Assert.That(registry.Offices.Count, Is.EqualTo(rowCounts["offices.csv"]));
			Assert.That(registry.Furniture.Count, Is.EqualTo(rowCounts["furniture.csv"]));
			Assert.That(registry.FurnitureEffects.Count, Is.EqualTo(rowCounts["furniture_effects.csv"]));
			Assert.That(registry.StartingFurniture.Count, Is.EqualTo(rowCounts["starting_furniture.csv"]));
			Assert.That(registry.StartingEmployees.Count, Is.EqualTo(rowCounts["starting_employees.csv"]));
			Assert.That(registry.WorkPackages.Count, Is.EqualTo(rowCounts["work_packages.csv"]));
			Assert.That(registry.Balance.Count, Is.EqualTo(rowCounts["balance.csv"]));
			Assert.That(registry.EmployeeNames.Count, Is.EqualTo(rowCounts["employee_names.csv"]));
			Assert.That(registry.Roles.Count, Is.EqualTo(rowCounts["roles.csv"]));
			Assert.That(registry.GameDesign.Genres.Count, Is.EqualTo(rowCounts["genres.csv"]));
			Assert.That(registry.GameDesign.Topics.Count, Is.EqualTo(rowCounts["topics.csv"]));
			Assert.That(registry.GameDesign.Audiences.Count, Is.EqualTo(rowCounts["audiences.csv"]));
			Assert.That(registry.GameDesign.Platforms.Count, Is.EqualTo(rowCounts["platforms.csv"]));
			Assert.That(registry.GameDesign.ProjectSizes.Count, Is.EqualTo(rowCounts["project_sizes.csv"]));
			Assert.That(registry.Eras.Count, Is.EqualTo(rowCounts["eras.csv"]));
			Assert.That(registry.Eras.Select(era => era.StartWeek), Is.EqualTo(new[] { 1, 97, 337, 673 }));
			Assert.That(registry.Offices.Count, Is.EqualTo(4));
			Assert.That(registry.Furniture.Count, Is.EqualTo(24));
			Assert.That(registry.DemoFurniture.Count(), Is.EqualTo(10));
			Assert.That(registry.StartingEmployees.Count, Is.EqualTo(2));
			Assert.That(registry.StartingFurniture.Count, Is.EqualTo(3));
			Assert.That(registry.GameDesign.DemoGenres, Has.Count.EqualTo(4));
			Assert.That(registry.GameDesign.DemoTopics, Has.Count.EqualTo(8));
			Assert.That(registry.GameDesign.DemoPlatforms.Select(item => item.Id), Is.EqualTo(new[] { "deskbox" }));
			Assert.That(registry.GameDesign.DemoProjectSizes.Select(item => item.Id), Is.EqualTo(new[] { "tiny" }));

			Assert.That(registry.TryGetOffice("garage", out OfficeContentDefinition office), Is.True);
			Assert.That(office.Width, Is.EqualTo(9));
			Assert.That(office.EntranceX, Is.EqualTo(2));
			Assert.That(office.EntranceZ, Is.EqualTo(1));
			OfficeGridDefinition grid = new(office);
			Assert.That(grid.Entrance, Is.EqualTo(new GridCell(office.EntranceX, office.EntranceZ)));
			Assert.That(registry.TryGetFurniture("desk", out FurnitureContentDefinition furniture), Is.True);
			Assert.That(furniture.PrefabId, Is.EqualTo("furniture.desk"));
			Assert.That(furniture.ApproachSide, Is.EqualTo(FurnitureApproachSide.South));
			Assert.That(registry.FurnitureEffects.Any(effect => effect.Kind == FurnitureEffectKind.Comfort &&
				effect.TypeId == "comfort"), Is.True);
			Assert.That(registry.TryGetWorkPackage("maintenance", out WorkPackageContentDefinition maintenance), Is.True);
			Assert.That(maintenance.RequiredResource, Is.EqualTo(WorkResourceKind.RobotService));
			Assert.That(registry.TryGetBalance("rescue_cooldown", out BalanceContentDefinition cooldown), Is.True);
			Assert.That(cooldown.Value, Is.EqualTo(16));
		}

		[Test]
		public void ReimportingGameDataKeepsContentDefinitionsStable()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string dataDirectory = Path.Combine(projectRoot, "GameData");
			string assetPath = $"Assets/_Project/Tests/EditMode/ContentDefinitions-{Guid.NewGuid():N}.asset";

			try
			{
				ContentDefinitionsImporter.ImportFromDirectory(dataDirectory, assetPath);
				ContentDefinitionsAsset asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ContentDefinitionsAsset>(assetPath);
				Assert.That(asset, Is.Not.Null);
				string firstImport = UnityEditor.EditorJsonUtility.ToJson(asset);

				ContentDefinitionsImporter.ImportFromDirectory(dataDirectory, assetPath);
				ContentDefinitionsAsset reimportedAsset =
					UnityEditor.AssetDatabase.LoadAssetAtPath<ContentDefinitionsAsset>(assetPath);
				Assert.That(UnityEditor.EditorJsonUtility.ToJson(reimportedAsset), Is.EqualTo(firstImport));
				ContentRegistry registry = reimportedAsset.Validate();
				Assert.That(registry.Furniture.Count, Is.EqualTo(24));
				Assert.That(registry.GameDesign.DemoGenres, Has.Count.EqualTo(4));
			}
			finally
			{
				UnityEditor.AssetDatabase.DeleteAsset(assetPath);
			}
		}

		[Test]
		public void RoleDefinitionsUseGameDataRatesAndDemoAvailability()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();

			Assert.That(registry.DemoRoles.Select(item => item.Id), Is.EquivalentTo(new[]
			{
				"generalist", "programmer", "designer", "qa"
			}));
			Assert.That(registry.TryGetRole("generalist", out RoleContentDefinition generalist), Is.True);
			Assert.That(generalist.WorkRateBasisPoints("research"), Is.EqualTo(8000));
			Assert.That(generalist.WorkRateBasisPoints("programming"), Is.EqualTo(8000));
			Assert.That(generalist.WorkRateBasisPoints("qa"), Is.EqualTo(8000));
			Assert.That(registry.TryGetRole("programmer", out RoleContentDefinition programmer), Is.True);
			Assert.That(programmer.WorkRateBasisPoints("research"), Is.EqualTo(10000));
			Assert.That(programmer.WorkRateBasisPoints("design"), Is.EqualTo(7000));
			Assert.That(programmer.WorkRateBasisPoints("programming"), Is.EqualTo(10000));
			Assert.That(registry.TryGetRole("designer", out RoleContentDefinition designer), Is.True);
			Assert.That(designer.WorkRateBasisPoints("research"), Is.EqualTo(7500));
			Assert.That(designer.WorkRateBasisPoints("design"), Is.EqualTo(10000));
			Assert.That(designer.WorkRateBasisPoints("programming"), Is.EqualTo(6500));
			Assert.That(registry.TryGetRole("qa", out RoleContentDefinition qa), Is.True);
			Assert.That(qa.WorkRateBasisPoints("research"), Is.EqualTo(6500));
			Assert.That(qa.WorkRateBasisPoints("qa"), Is.EqualTo(10000));
			Assert.That(qa.WorkRateBasisPoints("programming"), Is.EqualTo(6500));
			Assert.That(programmer.WorkRateBasisPoints("support"), Is.EqualTo(6000));
			Assert.That(registry.TryGetRole("artist", out RoleContentDefinition artist), Is.True);
			Assert.That(artist.Demo, Is.False);
		}

		[Test]
		public void FurnitureDefinitionsIncludeRequiredCatalogMetadataForAllDemoItems()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			FurnitureContentDefinition[] demoFurniture = registry.DemoFurniture.ToArray();

			Assert.That(demoFurniture, Has.Length.EqualTo(10));
			Assert.That(demoFurniture.Select(item => item.Id), Is.EquivalentTo(new[]
			{
				"desk", "dev_workstation", "qa_stand", "meeting_table", "planning_board", "kitchen", "partition", "sofa",
				"plant", "training"
			}));
			Assert.That(registry.TryGetFurniture("qa_stand", out FurnitureContentDefinition qaStand), Is.True);
			Assert.That(qaStand.Category, Is.EqualTo(FurnitureCategory.QualityAssurance));
			Assert.That(registry.TryGetFurniture("decoration", out FurnitureContentDefinition decoration), Is.True);
			Assert.That(decoration.Category, Is.EqualTo(FurnitureCategory.Decor));
			Assert.That(registry.TryGetFurniture("local_ai_server", out FurnitureContentDefinition server), Is.True);
			Assert.That(server.Category, Is.EqualTo(FurnitureCategory.Infrastructure));
			foreach (FurnitureContentDefinition furniture in demoFurniture)
			{
				Assert.That(Enum.IsDefined(typeof(FurnitureCategory), furniture.Category), Is.True, furniture.Id);
				Assert.That(furniture.Footprint.Width, Is.GreaterThan(0), furniture.Id);
				Assert.That(furniture.Footprint.Depth, Is.GreaterThan(0), furniture.Id);
				Assert.That(furniture.Cost, Is.GreaterThanOrEqualTo(0), furniture.Id);
				Assert.That(furniture.PrefabId, Is.Not.Empty, furniture.Id);
				Assert.That(furniture.UnlockEraId, Is.Not.Empty, furniture.Id);
				Assert.That(furniture.Capacity.DeskSlots, Is.EqualTo(furniture.DeskSlots), furniture.Id);
				Assert.That(furniture.Capacity.QaSlots, Is.EqualTo(furniture.QaSlots), furniture.Id);
				Assert.That(furniture.Capacity.ComputeCapacity, Is.EqualTo(furniture.ComputeCapacity), furniture.Id);
				Assert.That(furniture.Capacity.ChargeSlots, Is.EqualTo(furniture.ChargeSlots), furniture.Id);
				Assert.That(furniture.Capacity.PowerDraw, Is.EqualTo(furniture.PowerDraw), furniture.Id);
				Assert.That(furniture.Capacity.EquipmentRateBasisPoints, Is.EqualTo(furniture.EquipmentRateBasisPoints), furniture.Id);
				Assert.That(furniture.Capacity.TrainingSlots, Is.EqualTo(furniture.TrainingSlots), furniture.Id);
				Assert.That(furniture.Capacity.SupportSlots, Is.EqualTo(furniture.SupportSlots), furniture.Id);
			}
		}

		[Test]
		public void FurnitureGeometryAndPriceUseContentDefinitions()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			Assert.That(registry.TryGetFurniture("qa_stand", out FurnitureContentDefinition qaStand), Is.True);
			Assert.That(registry.TryGetFurniture("desk", out FurnitureContentDefinition desk), Is.True);
			Assert.That(registry.TryGetFurniture("kitchen", out FurnitureContentDefinition kitchen), Is.True);
			Assert.That(registry.TryGetFurniture("meeting_table", out FurnitureContentDefinition meetingTable), Is.True);
			Assert.That(registry.TryGetFurniture("decoration", out FurnitureContentDefinition decorationDefinition), Is.True);
			Assert.That(OfficeGrid.Price(desk), Is.EqualTo(desk.Cost));
			Assert.That(OfficeGrid.Size(qaStand, 1), Is.EqualTo((2, 1)));
			Assert.That(OfficeGrid.Size(kitchen, 0), Is.EqualTo((2, 1)));
			Assert.Throws<ArgumentOutOfRangeException>(() => OfficeGrid.Size(qaStand, 4));

			(GridCell? Approach, (int Width, int Depth) Size)[] rotations =
			{
				(new GridCell(4, 1), (1, 2)),
				(new GridCell(3, 2), (2, 1)),
				(new GridCell(4, 4), (1, 2)),
				(new GridCell(6, 2), (2, 1))
			};
			for (int rotation = 0; rotation < rotations.Length; rotation++)
			{
				FurnitureState item = new() { DefinitionId = qaStand.Id, X = 4, Z = 2, Rotation = rotation };
				Assert.That(OfficeGrid.ApproachCell(item, qaStand), Is.EqualTo(rotations[rotation].Approach), rotation.ToString());
				Assert.That(OfficeGrid.Size(qaStand, rotation), Is.EqualTo(rotations[rotation].Size), rotation.ToString());
			}
			Assert.That(OfficeGrid.ApproachCell(
				new FurnitureState { DefinitionId = decorationDefinition.Id, X = 1, Z = 1 }, decorationDefinition), Is.Null);

			FurnitureState table = new() { DefinitionId = meetingTable.Id, X = 2, Z = 1 };
			for (int rotation = 0; rotation < 4; rotation++)
				Assert.That(OfficeGrid.Size(meetingTable, rotation), Is.EqualTo((2, 2)), rotation.ToString());
			Assert.That(OfficeGrid.Covers(table, 2, 1, meetingTable), Is.True);
			Assert.That(OfficeGrid.Covers(table, 3, 2, meetingTable), Is.True);
			Assert.That(OfficeGrid.Covers(table, 4, 2, meetingTable), Is.False);
			Assert.That(OfficeGrid.Validate(new[] { table }, new OfficeGridDefinition(3, 2, new GridCell(0, 0)), registry),
				Is.EqualTo(PlacementIssue.Outside));

			OfficeGridDefinition grid = new(3, 2, new GridCell(0, 0));
			FurnitureState invalidRotation = new() { DefinitionId = qaStand.Id, X = 1, Z = 0, Rotation = 4 };
			FurnitureState rotatedEdge = new() { DefinitionId = qaStand.Id, X = 2, Z = 1, Rotation = 1 };
			FurnitureState decoration = new() { DefinitionId = "decoration", X = 1, Z = 0 };
			FurnitureState entranceDecoration = new()
			{
				DefinitionId = "decoration", X = grid.Entrance.X, Z = grid.Entrance.Z
			};
			FurnitureState workDesk = new() { DefinitionId = desk.Id, X = 2, Z = 1 };
			FurnitureState blockingPlant = new() { DefinitionId = "plant", X = 1, Z = 0 };

			Assert.That(OfficeGrid.Validate(new[] { invalidRotation }, grid, registry), Is.EqualTo(PlacementIssue.Outside));
			Assert.That(OfficeGrid.Validate(new[] { rotatedEdge }, grid, registry), Is.EqualTo(PlacementIssue.Outside));
			Assert.That(OfficeGrid.Validate(new[] { entranceDecoration }, grid, registry), Is.EqualTo(PlacementIssue.Occupied));
			Assert.That(OfficeGrid.Validate(new[] { decoration, workDesk }, grid, registry), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(OfficeGrid.Route(workDesk, new[] { decoration, workDesk }, grid, registry),
			Is.EqualTo(new[] { (0, 0), (1, 0), (2, 0) }));
			Assert.That(OfficeGrid.Validate(new[] { blockingPlant, workDesk }, grid, registry), Is.EqualTo(PlacementIssue.NoAccess));
			Assert.That(OfficeGrid.Validate(new[] { decoration, blockingPlant }, grid, registry), Is.EqualTo(PlacementIssue.Occupied));
			Assert.That(OfficeGrid.Validate(new[] { new FurnitureState { DefinitionId = "missing", X = 1, Z = 0 } }, grid, registry),
				Is.EqualTo(PlacementIssue.UnknownDefinition));
		}

		[Test]
		public void OfficeGridUsesContentDimensionsAndEntranceAndRejectsOutOfBoundsFootprints()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			Assert.That(registry.Offices.Count, Is.EqualTo(4));
			CompanyBalance balance = new(registry);
			foreach (OfficeContentDefinition office in registry.Offices)
			{
				OfficeGridDefinition grid = new(office);
				Assert.That(grid.Width, Is.EqualTo(office.Width), office.Id);
				Assert.That(grid.Depth, Is.EqualTo(office.Depth), office.Id);
				Assert.That(grid.Entrance, Is.EqualTo(new GridCell(office.EntranceX, office.EntranceZ)), office.Id);
				Assert.That(grid.EntranceRotation, Is.EqualTo(office.ReservedEntranceRotation), office.Id);
				Assert.That(grid.Contains(grid.Entrance.X, grid.Entrance.Z), Is.True, office.Id);
				FurnitureState entranceBlocker = new()
				{
					Kind = FurnitureKind.Desk,
					X = grid.Entrance.X,
					Z = grid.Entrance.Z
				};
				Assert.That(OfficeGrid.Validate(new[] { entranceBlocker }, grid), Is.EqualTo(PlacementIssue.Occupied), office.Id);

				FurnitureState negativeDesk = new() { Kind = FurnitureKind.Desk, X = -1, Z = 0 };
				Assert.That(OfficeGrid.Validate(new[] { negativeDesk }, grid), Is.EqualTo(PlacementIssue.Outside), office.Id);

				FurnitureState edgeDesk = new()
				{
					Kind = FurnitureKind.Desk,
					X = grid.Width - 1,
					Z = grid.Depth - 1
				};
				Assert.That(OfficeGrid.Validate(new[] { edgeDesk }, grid), Is.EqualTo(PlacementIssue.Valid), office.Id);
				IReadOnlyList<(int X, int Z)> route = OfficeGrid.Route(edgeDesk, new[] { edgeDesk }, grid);
				Assert.That(route.First(), Is.EqualTo((grid.Entrance.X, grid.Entrance.Z)), office.Id);
				Assert.That(route.Last(), Is.EqualTo(OfficeGrid.Approach(edgeDesk)), office.Id);
				Assert.That(OfficeGrid.Route(edgeDesk, new[] { edgeDesk }, grid), Is.EqualTo(route), office.Id);

				FurnitureState outsideQa = new()
				{
					Kind = FurnitureKind.QaStand,
					X = grid.Width - 1,
					Z = grid.Depth - 1
				};
				Assert.That(OfficeGrid.Validate(new[] { outsideQa }, grid), Is.EqualTo(PlacementIssue.Outside), office.Id);

				FurnitureState rotatedQa = new()
				{
					Kind = FurnitureKind.QaStand,
					X = grid.Width - 2,
					Z = grid.Depth - 1,
					Rotation = 1
				};
				Assert.That(OfficeGrid.Validate(new[] { rotatedQa }, grid), Is.EqualTo(PlacementIssue.Valid), office.Id);
			}

			OfficeGridDefinition garageGrid = new(balance.GetOffice("garage"));
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			Assert.That(OfficeGrid.Validate(state.Furniture, garageGrid), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(OfficeGrid.Validate(state.Furniture, garageGrid, registry), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(state.Furniture.All(item => !string.IsNullOrWhiteSpace(item.DefinitionId)), Is.True);
			CompanySimulation simulation = new(state, RescueRules.Disabled, balance);
			OfficeContentDefinition garage = balance.GetOffice("garage");
			Assert.That(
				simulation.PreviewPlacement(FurnitureKind.Desk, garage.EntranceX, garage.EntranceZ, 0),
				Is.EqualTo(PlacementIssue.Occupied)
			);
		}

		[Test]
		public void OfficeGridRejectsInvalidDefinitionsAndRotations()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new OfficeGridDefinition(0, 6, new GridCell(0, 0)));
			Assert.Throws<ArgumentOutOfRangeException>(() => new OfficeGridDefinition(9, 6, new GridCell(-1, 0)));
			Assert.Throws<ArgumentOutOfRangeException>(() => new OfficeGridDefinition(9, 6, new GridCell(0, 0), 4));

			OfficeGridDefinition grid = new(9, 6, new GridCell(2, 1));
			for (int rotation = 0; rotation < 4; rotation++)
			{
				(int width, int depth) = OfficeGrid.Size(FurnitureKind.QaStand, rotation);
				Assert.That((width, depth), Is.EqualTo(rotation % 2 == 0 ? (1, 2) : (2, 1)));
				FurnitureState item = new() { Kind = FurnitureKind.QaStand, X = 4, Z = 2, Rotation = rotation };
				(int x, int z) = OfficeGrid.Approach(item);
				Assert.That((x, z), Is.EqualTo(rotation switch
				{
					0 => (4, 1),
					1 => (3, 2),
					2 => (4, 4),
					_ => (6, 2)
				}));
			}

			FurnitureState invalidRotation = new() { Kind = FurnitureKind.Desk, X = 0, Z = 0, Rotation = 4 };
			Assert.That(OfficeGrid.Validate(new[] { invalidRotation }, grid), Is.EqualTo(PlacementIssue.Outside));
		}

		[Test]
		public void ContentRegistryRejectsMissingAndDuplicateStableIds()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			OfficeContentDefinition missingId = new("", "office.invalid", "indie", true, 9, 6, 0, 250, 6, 0, 4, 2, 1, 0);

			ContentValidationException missingIdException = Assert.Throws<ContentValidationException>(() => new ContentRegistry(
				new[] { missingId }, registry.Furniture, registry.FurnitureEffects, registry.StartingFurniture,
				registry.StartingEmployees, registry.WorkPackages, registry.Balance));
			Assert.That(missingIdException.Message, Does.Contain("missing ID"));

			ContentValidationException duplicateIdException = Assert.Throws<ContentValidationException>(() => new ContentRegistry(
				registry.Offices, registry.Furniture.Concat(new[] { registry.Furniture[0] }), registry.FurnitureEffects,
				registry.StartingFurniture, registry.StartingEmployees, registry.WorkPackages, registry.Balance));
			Assert.That(duplicateIdException.Message, Does.Contain("duplicate ID"));
		}

		[Test]
		public void ContentAssetValidationRejectsMissingAndDuplicateIds()
		{
			ContentDefinitionsAsset missingIdAsset = CreateValidationAsset(new[] { new OfficeContentData { Id = "" } });
			try
			{
				Assert.Throws<ContentValidationException>(() => missingIdAsset.Validate());
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(missingIdAsset);
			}

			ContentDefinitionsAsset duplicateIdAsset = CreateValidationAsset(new[]
			{
				new OfficeContentData { Id = "garage" },
				new OfficeContentData { Id = "garage" }
			});
			try
			{
				Assert.Throws<ContentValidationException>(() => duplicateIdAsset.Validate());
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(duplicateIdAsset);
			}
		}

		[Test]
		public void ContentRegistryCollectionsAndRecordsAreImmutable()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			IList<FurnitureContentDefinition> furniture = (IList<FurnitureContentDefinition>)registry.Furniture;
			IList<EmployeeNameContentDefinition> employeeNames = (IList<EmployeeNameContentDefinition>)registry.EmployeeNames;

			Assert.Throws<NotSupportedException>(() => furniture[0] = furniture[1]);
			Assert.Throws<NotSupportedException>(() => employeeNames[0] = employeeNames[1]);
			Assert.That(typeof(FurnitureContentDefinition).GetProperties().All(property => property.SetMethod == null), Is.True);
			Assert.That(typeof(EmployeeNameContentDefinition).GetProperties().All(property => property.SetMethod == null), Is.True);
			Assert.That(registry.TryGetFurniture("desk", out _), Is.True);
			Assert.That(registry.TryGetFurniture("Desk", out _), Is.False);
			Assert.That(registry.EmployeeNames.Count, Is.GreaterThan(0));
		}

		[Test]
		public void EmployeeNameCsvImportsTheSeededNamePoolAndRejectsUnknownKinds()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string sourcePath = Path.Combine(projectRoot, "GameData", "employee_names.csv");
			string[] lines = File.ReadAllLines(sourcePath);
			EmployeeNameContentData[] names = ContentDefinitionsImporter.ParseEmployeeNames(string.Join("\n", lines));

			Assert.That(names.Length, Is.EqualTo(lines.Length - 1));
			Assert.That(names.Any(item => item.NameKind == "given"), Is.True);
			Assert.That(names.Any(item => item.NameKind == "family"), Is.True);

			string invalidKind = string.Join("\n", new[] { lines[0], lines[1].Replace(",given", ",nickname") }
				.Concat(lines.Skip(2)));
			ContentValidationException exception = Assert.Throws<ContentValidationException>(() =>
				ContentDefinitionsImporter.ParseEmployeeNames(invalidKind, "employee_names.fixture.csv"));
			Assert.That(exception.Message, Does.Contain("employee_names.fixture.csv:2: unknown name_kind value 'nickname'"));
		}

		[Test]
		public void SeededEmployeesAndCandidatesUseImportedNamesAndAvatarIds()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			CompanyBalance balance = new(registry);
			CompanyState first = CompanySimulation.Create(100, 42, balance);
			CompanyState second = CompanySimulation.Create(100, 42, balance);
			HashSet<string> givenNames = new(registry.EmployeeNames.Where(item => item.NameKind == "given")
				.Select(item => item.Name), StringComparer.Ordinal);
			HashSet<string> familyNames = new(registry.EmployeeNames.Where(item => item.NameKind == "family")
				.Select(item => item.Name), StringComparer.Ordinal);

			foreach ((string Name, string AvatarId) person in first.Employees.Select(item => (item.Name, item.AvatarId))
				.Concat(first.Candidates.Select(item => (item.Name, item.AvatarId))))
			{
				string[] parts = person.Name.Split(' ');
				Assert.That(parts.Length, Is.GreaterThanOrEqualTo(2));
				Assert.That(givenNames.Contains(parts[0]), Is.True);
				Assert.That(familyNames.Contains(parts[1]), Is.True);
				Assert.That(person.AvatarId, Does.StartWith("avatar_"));
			}

			Assert.That(first.Candidates.Select(item => (item.Id, item.Name, item.AvatarId, item.DefinitionId, item.Skill, item.Salary)),
				Is.EqualTo(second.Candidates.Select(item => (item.Id, item.Name, item.AvatarId, item.DefinitionId, item.Skill, item.Salary))));
		}

		[Test]
		public void FurnitureCsvReportsUnknownColumnsAndEnumsWithSourceLines()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string sourcePath = Path.Combine(projectRoot, "GameData", "furniture.csv");
			string[] lines = File.ReadAllLines(sourcePath);
			string unknownColumn = string.Join("\n", new[] { lines[0].Replace("blocks_walk", "unexpected_column") }
				.Concat(lines.Skip(1)));
			ContentValidationException columnException = Assert.Throws<ContentValidationException>(() =>
				ContentDefinitionsImporter.ParseFurnitureCsv(unknownColumn, "furniture.fixture.csv"));
			Assert.That(columnException.Message, Does.Contain("furniture.fixture.csv:1: unknown column 'unexpected_column'"));

			string invalidEnum = string.Join("\n", new[] { lines[0] }.Concat(lines.Skip(1)
				.Select(line => line.Replace(",south,", ",east,"))));
			ContentValidationException enumException = Assert.Throws<ContentValidationException>(() =>
				ContentDefinitionsImporter.ParseFurnitureCsv(invalidEnum, "furniture.fixture.csv"));
			Assert.That(enumException.Message, Does.Contain("furniture.fixture.csv:2: unknown approach_side value 'east'"));

			string invalidCategory = string.Join("\n", new[] { lines[0] }.Concat(lines.Skip(1)
				.Select(line => line.Replace(",work", ",unlisted"))));
			ContentValidationException categoryException = Assert.Throws<ContentValidationException>(() =>
				ContentDefinitionsImporter.ParseFurnitureCsv(invalidCategory, "furniture.fixture.csv"));
			Assert.That(categoryException.Message, Does.Contain("furniture.fixture.csv:2: unknown category value 'unlisted'"));
		}

		[Test]
		public void FurnitureCsvRejectsMissingAndDuplicateIdsAtTheirRows()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string sourcePath = Path.Combine(projectRoot, "GameData", "furniture.csv");
			string[] lines = File.ReadAllLines(sourcePath);

			string[] missingIdLines = (string[])lines.Clone();
			missingIdLines[1] = missingIdLines[1].Substring(missingIdLines[1].IndexOf(','));
			ContentValidationException missingIdException = Assert.Throws<ContentValidationException>(() =>
				ContentDefinitionsImporter.ParseFurnitureCsv(string.Join("\n", missingIdLines), "furniture.fixture.csv"));
			Assert.That(missingIdException.Message, Does.Contain("furniture.fixture.csv:2: 'id' is required"));

			string[] duplicateIdLines = (string[])lines.Clone();
			int separator = duplicateIdLines[2].IndexOf(',');
			duplicateIdLines[2] = "desk" + duplicateIdLines[2].Substring(separator);
			ContentValidationException duplicateIdException = Assert.Throws<ContentValidationException>(() =>
				ContentDefinitionsImporter.ParseFurnitureCsv(string.Join("\n", duplicateIdLines), "furniture.fixture.csv"));
			Assert.That(duplicateIdException.Message, Does.Contain("furniture.fixture.csv:3: duplicate ID 'desk'"));
		}

		[Test]
		public void CompanySavePayloadPersistsFurnitureIdsWithoutPresentationPrefabReferences()
		{
			ContentRegistry registry = ContentDefinitionsAsset.LoadRegistry();
			CompanyBalance balance = new(registry);
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			string json = JsonUtility.ToJson(CompanyStateDto.FromState(state));
			CompanyStateDto restoredDto = JsonUtility.FromJson<CompanyStateDto>(json);
			CompanyState restored = restoredDto.ToState();

			Assert.That(json.ToLowerInvariant(), Does.Not.Contain("prefab"));
			Assert.That(restored.Furniture.Select(item => item.DefinitionId),
				Is.EqualTo(state.Furniture.Select(item => item.DefinitionId)));
		}

		private static ContentDefinitionsAsset CreateValidationAsset(OfficeContentData[] offices)
		{
			ContentDefinitionsAsset asset = ScriptableObject.CreateInstance<ContentDefinitionsAsset>();
			asset.ReplaceContents(
				offices,
				new[] { new FurnitureContentData { Id = "desk" } },
				new[] { new FurnitureEffectContentData { FurnitureId = "desk", Kind = FurnitureEffectKind.Comfort, TargetId = "human" } },
				new[] { new StartingFurnitureContentData { InstanceId = 1 } },
				new[] { new StartingEmployeeContentData { InstanceId = 1 } },
				new[] { new WorkPackageContentData { Id = "design" } },
				new[] { new BalanceContentData { Id = "start_cash" } },
				new[]
				{
					new EmployeeNameContentData { Id = "given_001", Name = "Alex", NameKind = "given" },
					new EmployeeNameContentData { Id = "family_001", Name = "Chen", NameKind = "family" }
				}
			);

			return asset;
		}
	}
}