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

			Assert.That(registry.TryGetOffice("garage", out OfficeContentDefinition office), Is.True);
			Assert.That(office.Width, Is.EqualTo(9));
			Assert.That(office.EntranceX, Is.EqualTo(2));
			Assert.That(office.EntranceZ, Is.EqualTo(1));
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

			Assert.Throws<NotSupportedException>(() => furniture[0] = furniture[1]);
			Assert.That(typeof(FurnitureContentDefinition).GetProperties().All(property => property.SetMethod == null), Is.True);
			Assert.That(registry.TryGetFurniture("desk", out _), Is.True);
			Assert.That(registry.TryGetFurniture("Desk", out _), Is.False);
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
		public void CompanySavePayloadDoesNotContainPresentationPrefabReferences()
		{
			CompanyState state = CompanySimulation.Create(100, 42);
			string json = JsonUtility.ToJson(CompanyStateDto.FromState(state));

			Assert.That(json.ToLowerInvariant(), Does.Not.Contain("prefab"));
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
				new[] { new BalanceContentData { Id = "start_cash" } }
			);

			return asset;
		}
	}
}