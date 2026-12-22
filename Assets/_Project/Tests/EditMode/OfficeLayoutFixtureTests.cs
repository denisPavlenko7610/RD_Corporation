using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class OfficeLayoutFixtureTests
	{
		private static readonly OfficeLayoutFixture[] Layouts =
		{
			new OfficeLayoutFixture("LD-G0", "garage", 4, new[]
			{
				new FurniturePlacementFixture("desk", 1, 4),
				new FurniturePlacementFixture("desk", 3, 4),
				new FurniturePlacementFixture("qa_stand", 7, 2)
			}),
			new OfficeLayoutFixture("LD-G1", "garage", 12, new[]
			{
				new FurniturePlacementFixture("desk", 1, 4),
				new FurniturePlacementFixture("desk", 3, 4),
				new FurniturePlacementFixture("desk", 5, 4),
				new FurniturePlacementFixture("desk", 8, 4),
				new FurniturePlacementFixture("desk", 0, 2),
				new FurniturePlacementFixture("desk", 4, 2),
				new FurniturePlacementFixture("qa_stand", 7, 2),
				new FurniturePlacementFixture("kitchen", 0, 5),
				new FurniturePlacementFixture("training", 6, 4)
			}),
			new OfficeLayoutFixture("LD-L1", "loft", 26, new[]
			{
				new FurniturePlacementFixture("desk", 0, 3),
				new FurniturePlacementFixture("desk", 2, 3),
				new FurniturePlacementFixture("desk", 4, 3),
				new FurniturePlacementFixture("desk", 6, 3),
				new FurniturePlacementFixture("desk", 8, 3),
				new FurniturePlacementFixture("desk", 10, 3),
				new FurniturePlacementFixture("desk", 0, 6),
				new FurniturePlacementFixture("desk", 2, 6),
				new FurniturePlacementFixture("desk", 4, 6),
				new FurniturePlacementFixture("desk", 6, 6),
				new FurniturePlacementFixture("desk", 8, 6),
				new FurniturePlacementFixture("desk", 10, 6),
				new FurniturePlacementFixture("qa_stand", 11, 2),
				new FurniturePlacementFixture("qa_stand", 11, 5),
				new FurniturePlacementFixture("meeting_table", 0, 0, 2),
				new FurniturePlacementFixture("kitchen", 7, 0, 2),
				new FurniturePlacementFixture("training", 9, 5),
				new FurniturePlacementFixture("support", 1, 5)
			}),
			new OfficeLayoutFixture("LD-S1", "studio", 36, new[]
			{
				new FurniturePlacementFixture("dev_workstation", 0, 3),
				new FurniturePlacementFixture("desk", 1, 3),
				new FurniturePlacementFixture("desk", 2, 3),
				new FurniturePlacementFixture("dev_workstation", 3, 3),
				new FurniturePlacementFixture("desk", 4, 3),
				new FurniturePlacementFixture("desk", 5, 3),
				new FurniturePlacementFixture("dev_workstation", 6, 3),
				new FurniturePlacementFixture("desk", 7, 3),
				new FurniturePlacementFixture("desk", 8, 3),
				new FurniturePlacementFixture("dev_workstation", 9, 3),
				new FurniturePlacementFixture("dev_workstation", 0, 7),
				new FurniturePlacementFixture("desk", 1, 7),
				new FurniturePlacementFixture("desk", 2, 7),
				new FurniturePlacementFixture("dev_workstation", 3, 7),
				new FurniturePlacementFixture("desk", 4, 7),
				new FurniturePlacementFixture("desk", 5, 7),
				new FurniturePlacementFixture("dev_workstation", 6, 7),
				new FurniturePlacementFixture("desk", 7, 7),
				new FurniturePlacementFixture("desk", 8, 7),
				new FurniturePlacementFixture("dev_workstation", 9, 7),
				new FurniturePlacementFixture("qa_stand", 11, 3),
				new FurniturePlacementFixture("qa_stand", 13, 3),
				new FurniturePlacementFixture("support", 15, 3),
				new FurniturePlacementFixture("training", 11, 7),
				new FurniturePlacementFixture("meeting_table", 13, 7),
				new FurniturePlacementFixture("kitchen", 0, 0, 2),
				new FurniturePlacementFixture("quiet_booth", 15, 7)
			}),
			new OfficeLayoutFixture("LD-H1", "hq", 62, new[]
			{
				new FurniturePlacementFixture("desk", 0, 3),
				new FurniturePlacementFixture("desk", 1, 3),
				new FurniturePlacementFixture("desk", 2, 3),
				new FurniturePlacementFixture("desk", 3, 3),
				new FurniturePlacementFixture("desk", 4, 3),
				new FurniturePlacementFixture("desk", 5, 3),
				new FurniturePlacementFixture("desk", 6, 3),
				new FurniturePlacementFixture("desk", 7, 3),
				new FurniturePlacementFixture("desk", 8, 3),
				new FurniturePlacementFixture("desk", 9, 3),
				new FurniturePlacementFixture("desk", 0, 7),
				new FurniturePlacementFixture("desk", 1, 7),
				new FurniturePlacementFixture("desk", 2, 7),
				new FurniturePlacementFixture("desk", 3, 7),
				new FurniturePlacementFixture("desk", 4, 7),
				new FurniturePlacementFixture("desk", 5, 7),
				new FurniturePlacementFixture("desk", 6, 7),
				new FurniturePlacementFixture("desk", 7, 7),
				new FurniturePlacementFixture("desk", 8, 7),
				new FurniturePlacementFixture("desk", 9, 7),
				new FurniturePlacementFixture("desk", 0, 11),
				new FurniturePlacementFixture("desk", 1, 11),
				new FurniturePlacementFixture("desk", 2, 11),
				new FurniturePlacementFixture("desk", 3, 11),
				new FurniturePlacementFixture("desk", 4, 11),
				new FurniturePlacementFixture("desk", 5, 11),
				new FurniturePlacementFixture("desk", 6, 11),
				new FurniturePlacementFixture("desk", 7, 11),
				new FurniturePlacementFixture("desk", 8, 11),
				new FurniturePlacementFixture("desk", 9, 11),
				new FurniturePlacementFixture("qa_stand", 11, 3),
				new FurniturePlacementFixture("qa_stand", 13, 3),
				new FurniturePlacementFixture("qa_stand", 15, 3),
				new FurniturePlacementFixture("qa_stand", 17, 3),
				new FurniturePlacementFixture("local_ai_server", 11, 7),
				new FurniturePlacementFixture("local_ai_server", 13, 7),
				new FurniturePlacementFixture("local_ai_server", 15, 7),
				new FurniturePlacementFixture("local_ai_server", 17, 7),
				new FurniturePlacementFixture("charge_station", 11, 11),
				new FurniturePlacementFixture("charge_station", 13, 11),
				new FurniturePlacementFixture("charge_station", 15, 11),
				new FurniturePlacementFixture("charge_station", 17, 11),
				new FurniturePlacementFixture("charge_station", 18, 11),
				new FurniturePlacementFixture("charge_station", 19, 11),
				new FurniturePlacementFixture("robot_service", 18, 6)
			})
		};

		[Test]
		public void LayoutFixturesFitTheirOfficeAndHaveReachableApproaches()
		{
			ContentRegistry content = ContentDefinitionsAsset.LoadRegistry();
			Assert.That(Layouts.Select(item => item.Id), Is.EquivalentTo(new[]
			{
				"LD-G0", "LD-G1", "LD-L1", "LD-S1", "LD-H1"
			}));

			foreach (OfficeLayoutFixture fixture in Layouts)
			{
				Assert.That(content.TryGetOffice(fixture.OfficeId, out OfficeContentDefinition office), Is.True,
					fixture.Id);
				List<FurnitureState> furniture = fixture.Placements
					.Select((placement, index) => ToValidationState(placement, index + 1)).ToList();
				int occupiedCells = fixture.Placements.Sum(placement =>
				{
					Assert.That(content.TryGetFurniture(placement.FurnitureId, out FurnitureContentDefinition definition),
						Is.True, fixture.Id);
					(int width, int depth) = OfficeGrid.Size(definition, placement.Rotation);
					return width * depth;
				});

				Assert.That(occupiedCells, Is.EqualTo(fixture.ExpectedOccupiedCells), fixture.Id);

				Assert.That(
					OfficeGrid.Validate(furniture, new OfficeGridDefinition(office), content),
					Is.EqualTo(PlacementIssue.Valid),
					fixture.Id
				);
			}
		}

		[Test]
		public void NewCompanyDoesNotIncludeNonStartingLayoutFixtures()
		{
			OfficeLayoutFixture startingLayout = Layouts.Single(item => item.Id == "LD-G0");
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(0, 42, balance);
			HashSet<(string FurnitureId, int X, int Z, int Rotation)> approvedPlacements = startingLayout.Placements
				.Select(item => (item.FurnitureId, item.X, item.Z, item.Rotation)).ToHashSet();

			Assert.That(state.OfficeId, Is.EqualTo(startingLayout.OfficeId));
			Assert.That(state.Furniture, Is.Not.Empty);
			Assert.That(balance.Content.StartingFurniture.Select(item =>
				(item.FurnitureId, item.X, item.Z, item.Rotation)), Is.EquivalentTo(approvedPlacements));

			foreach (FurnitureState furniture in state.Furniture)
			{
				Assert.That(approvedPlacements.Contains((furniture.DefinitionId, furniture.X, furniture.Z, furniture.Rotation)),
					Is.True, $"Furniture {furniture.Id} is outside the approved starting layout.");
			}
		}

		private static FurnitureState ToValidationState(FurniturePlacementFixture placement, int id)
		{
			// Fixture geometry is resolved through DefinitionId; Kind only satisfies the legacy state shape.
			return new FurnitureState
			{
				Id = id,
				Kind = FurnitureKind.Desk,
				DefinitionId = placement.FurnitureId,
				X = placement.X,
				Z = placement.Z,
				Rotation = placement.Rotation
			};
		}

		private sealed class OfficeLayoutFixture
		{
			public string Id { get; }
			public string OfficeId { get; }
			public int ExpectedOccupiedCells { get; }
			public FurniturePlacementFixture[] Placements { get; }

			public OfficeLayoutFixture(
				string id,
				string officeId,
				int expectedOccupiedCells,
				FurniturePlacementFixture[] placements
			)
			{
				Id = id;
				OfficeId = officeId;
				ExpectedOccupiedCells = expectedOccupiedCells;
				Placements = placements;
			}
		}

		private readonly struct FurniturePlacementFixture
		{
			public string FurnitureId { get; }
			public int X { get; }
			public int Z { get; }
			public int Rotation { get; }

			public FurniturePlacementFixture(string furnitureId, int x, int z, int rotation = 0)
			{
				FurnitureId = furnitureId;
				X = x;
				Z = z;
				Rotation = rotation;
			}
		}
	}
}