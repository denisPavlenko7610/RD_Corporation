using System;
using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class BuildCatalogTests
	{
		[Test]
		public void CatalogValuesComeFromFurnitureDefinitions()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			CompanyQuerySnapshot snapshot = CompanyQuerySnapshot.Create(0, state, new AdvanceReport(), simulation);

			Assert.That(snapshot.Catalog, Is.Not.Empty);
			foreach (CompanyCatalogItemSnapshot item in snapshot.Catalog)
			{
				Assert.That(balance.TryGetFurniture(item.Kind, out FurnitureContentDefinition definition), Is.True, item.Kind.ToString());
				Assert.That(item.DefinitionId, Is.EqualTo(definition.Id));
				Assert.That(item.Category, Is.EqualTo(definition.Category), definition.Id);
				Assert.That(item.Price, Is.EqualTo(definition.Cost), definition.Id);
				Assert.That((item.Width, item.Depth), Is.EqualTo((definition.Width, definition.Depth)), definition.Id);
				Assert.That(item.DeskSlots, Is.EqualTo(definition.DeskSlots), definition.Id);
				Assert.That(item.QaSlots, Is.EqualTo(definition.QaSlots), definition.Id);
				Assert.That(item.TrainingSlots, Is.EqualTo(definition.TrainingSlots), definition.Id);
				Assert.That(item.SupportSlots, Is.EqualTo(definition.SupportSlots), definition.Id);
				Assert.That(item.PowerDraw, Is.EqualTo(definition.PowerDraw), definition.Id);
				Assert.That(item.HasApproach, Is.EqualTo(definition.ApproachSide != FurnitureApproachSide.None), definition.Id);
				Assert.That(
					item.Effects.Select(effect => (effect.Kind, effect.RadiusCells, effect.AmountBasisPoints)),
					Is.EqualTo(balance.Content.FurnitureEffects
						.Where(effect => effect.FurnitureId == definition.Id)
						.Select(effect => (effect.Kind, effect.RadiusCells, effect.AmountBasisPoints))),
					definition.Id
				);

				PlacementIssue unlockCheck = simulation.PreviewPlacement(item.Kind, -1, -1, 0);
				Assert.That(unlockCheck == PlacementIssue.Locked, Is.EqualTo(!item.Unlocked), definition.Id);
				Assert.That(item.UnlockEraId, Is.EqualTo(item.Unlocked ? null : definition.UnlockEraId), definition.Id);
				Assert.That(snapshot.FurnitureUnlocked(item.Kind), Is.EqualTo(item.Unlocked));
			}

			Assert.That(
				Enum.GetValues(typeof(FurnitureKind)).Cast<FurnitureKind>()
					.Where(kind => !balance.TryGetFurniture(kind, out _))
					.Any(kind => snapshot.CatalogItem(kind) != null),
				Is.False,
				"Kinds without a furniture definition must not be offered."
			);
		}

		[Test]
		public void GhostFootprintMatchesTheCommittedPlacement()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(100, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			Assert.That(balance.TryGetFurniture(FurnitureKind.PlanningBoard, out FurnitureContentDefinition board), Is.True);
			Assert.That(OfficeGrid.Size(board, 0), Is.Not.EqualTo(OfficeGrid.Size(FurnitureKind.PlanningBoard, 0)),
				"The fixture must exercise a definition footprint that differs from the legacy size.");

			CompanyQuerySnapshot before = CompanyQuerySnapshot.Create(0, state, new AdvanceReport(), simulation);
			(int x, int z) = Enumerable.Range(0, before.OfficeColumns)
				.SelectMany(column => Enumerable.Range(0, before.OfficeDepth).Select(row => (column, row)))
				.First(cell => simulation.PreviewPlacement(FurnitureKind.PlanningBoard, cell.column, cell.row, 1) == PlacementIssue.Valid);
			CompanyFootprintSnapshot ghost = before.Footprint(FurnitureKind.PlanningBoard, x, z, 1);

			CommandResult result = simulation.ExecuteCommand(new BuildFurnitureCommand(FurnitureKind.PlanningBoard, x, z, 1));
			Assert.That(result.Succeeded, Is.True);
			CompanyQuerySnapshot after = CompanyQuerySnapshot.Create(1, state, new AdvanceReport(), simulation);
			CompanyFurnitureSnapshot placed = after.Furniture.Single(item => item.Kind == FurnitureKind.PlanningBoard);

			Assert.That((placed.Width, placed.Depth), Is.EqualTo((ghost.Width, ghost.Depth)));
			Assert.That(placed.Approach, Is.EqualTo(ghost.Approach));
			for (int column = 0; column < after.OfficeColumns; column++)
			for (int row = 0; row < after.OfficeDepth; row++)
				Assert.That(placed.Covers(column, row), Is.EqualTo(ghost.Covers(column, row)), $"cell {column},{row}");
		}

		[Test]
		public void LegacyCatalogShowsDistrictLocksWithoutDefinitionValues()
		{
			CompanyState state = CompanySimulation.Create(100, 42);
			CompanySimulation simulation = new(state);
			CompanyQuerySnapshot snapshot = CompanyQuerySnapshot.Create(0, state, new AdvanceReport(), simulation);

			Assert.That(snapshot.Catalog.Select(item => item.Kind),
				Is.EqualTo(Enum.GetValues(typeof(FurnitureKind)).Cast<FurnitureKind>().Where(OfficeGrid.IsLegacyKind)));
			foreach (CompanyCatalogItemSnapshot item in snapshot.Catalog)
			{
				bool unlocked = CompanySimulation.DistrictUnlocked(OfficeGrid.FurnitureDistrict(item.Kind), state.Chapter);
				Assert.That(item.Unlocked, Is.EqualTo(unlocked), item.Kind.ToString());
				Assert.That(item.LockDistrict, Is.EqualTo(unlocked ? null : OfficeGrid.FurnitureDistrict(item.Kind)));
				Assert.That(item.Category, Is.Null);
				Assert.That(item.Price, Is.EqualTo(simulation.FurniturePrice(item.Kind)));
				Assert.That((item.Width, item.Depth), Is.EqualTo(OfficeGrid.Size(item.Kind, 0)));
			}
		}
	}
}
