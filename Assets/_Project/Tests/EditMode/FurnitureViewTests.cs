using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RD.Corporation.Tests
{
	public sealed class FurnitureViewTests
	{
		private static readonly Dictionary<string, string> Icons = new()
		{
			["desk"] = "desk", ["dev_workstation"] = "workstation", ["qa_stand"] = "qa", ["meeting_table"] = "meeting",
			["planning_board"] = "board", ["kitchen"] = "kitchen", ["partition"] = "partition", ["sofa"] = "sofa",
			["plant"] = "plant", ["training"] = "training"
		};

		private static ContentRegistry Content => SimulationTimeConfig.Load().Balance.Content;

		[Test]
		public void EveryDemoFurnitureIdHasAValidPrefabAndIcon()
		{
			FurnitureViewRegistry registry = FurnitureViewRegistry.Load();
			Assert.That(registry, Is.Not.Null, "The furniture view registry is missing from Resources.");

			IReadOnlyList<string> errors = registry.Validate(Content);
			Assert.That(errors, Is.Empty, string.Join("\n", errors));

			FurnitureContentDefinition[] demo = Content.Furniture.Where(item => item.Demo).ToArray();
			Assert.That(demo.Select(item => item.Id), Is.EquivalentTo(new[]
			{
				"desk", "dev_workstation", "qa_stand", "meeting_table", "planning_board", "kitchen", "partition", "sofa", "plant",
				"training"
			}));

			foreach (FurnitureContentDefinition definition in demo)
			{
				Assert.That(Enum.GetValues(typeof(FurnitureKind)).Cast<FurnitureKind>().Count(item =>
					CompanyBalance.TryGetFurnitureDefinitionId(item, out string id) && id == definition.Id), Is.EqualTo(1), definition.Id);
				string icon = $"Assets/_Project/UI/Icons/furn-{Icons[definition.Id]}.png";
				Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(icon), Is.Not.Null, $"{definition.Id} icon {icon}");
			}
		}

		[Test]
		public void ApproachAnchorsLandOnTheSimulationApproachCellForEveryRotation()
		{
			FurnitureViewRegistry registry = FurnitureViewRegistry.Load();
			foreach (FurnitureContentDefinition definition in Content.Furniture.Where(item => item.Demo))
			{
				Assert.That(registry.TryGetPrefab(definition.PrefabId, out GameObject prefab), Is.True, definition.Id);
				Transform anchor = prefab.transform.Find(FurnitureViewRegistry.ApproachAnchorName);
				for (int rotation = 0; rotation < 4; rotation++)
				{
					FurnitureState item = new() { X = 3, Z = 3, Rotation = rotation };
					(int width, int depth, GridCell? approach) = OfficeGrid.Footprint(item, definition);
					Assert.That(anchor != null, Is.EqualTo(approach.HasValue), definition.Id);
					if (anchor == null)
					{
						continue;
					}

					// The view places the prefab pivot at the footprint centre and turns it by 90 degrees per rotation step.
					Vector3 centre = new(item.X + (width - 1) / 2f, 0, item.Z + (depth - 1) / 2f);
					Vector3 cell = centre + Quaternion.Euler(0, rotation * 90, 0) * anchor.localPosition;
					Assert.That(Mathf.RoundToInt(cell.x), Is.EqualTo(approach.Value.X), $"{definition.Id} r{rotation}");
					Assert.That(Mathf.RoundToInt(cell.z), Is.EqualTo(approach.Value.Z), $"{definition.Id} r{rotation}");
					Assert.That(Mathf.Abs(cell.x - approach.Value.X) + Mathf.Abs(cell.z - approach.Value.Z), Is.LessThan(0.01f));
				}
			}
		}

		[Test]
		public void ValidationReportsMissingViewsNullPrefabsAndWrongColliders()
		{
			FurnitureViewRegistry source = FurnitureViewRegistry.Load();
			source.TryGetPrefab("furniture.sofa", out GameObject sofa);
			FurnitureViewRegistry registry = ScriptableObject.CreateInstance<FurnitureViewRegistry>();
			try
			{
				registry.SetEntries(new[]
				{
					new FurnitureViewEntry("furniture.desk", null),
					new FurnitureViewEntry("furniture.plant", sofa)
				});
				string errors = string.Join("\n", registry.Validate(Content));

				Assert.That(errors, Does.Contain("'furniture.desk' has no prefab"));
				Assert.That(errors, Does.Contain("'furniture.plant' collider"));
				Assert.That(errors, Does.Contain("'furniture.plant' has an 'ApproachAnchor' but no approach side"));
				Assert.That(errors, Does.Contain("Demo furniture 'kitchen' has no view"));
			}
			finally
			{
				Object.DestroyImmediate(registry);
			}
		}

		[Test]
		public void DefinitionOnlyKindsStayOutOfTheLegacyOffice()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanySimulation legacy = new(CompanySimulation.Create(100, 42));
			Assert.That(legacy.PreviewPlacement(FurnitureKind.Sofa, 2, 2, 0), Is.EqualTo(PlacementIssue.UnknownDefinition));

			CompanySimulation steam = new(CompanySimulation.Create(100, 42, balance), balance.RescueRules, balance);
			Assert.That(steam.FurnitureDefinition(FurnitureKind.DevWorkstation)?.Id, Is.EqualTo("dev_workstation"));
			Assert.That(OfficeGrid.IsWorkplace(FurnitureKind.DevWorkstation), Is.True);
			Assert.That(OfficeGrid.IsWorkplace(FurnitureKind.TrainingStation), Is.False);
		}
	}
}
