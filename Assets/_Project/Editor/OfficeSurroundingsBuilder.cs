using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RD.Corporation.Editor
{
	// Builds the scenery around each office from the Kenney city kits: an industrial yard for the garage, a shopping
	// street for the loft, a business district for the studio and a skyline for the HQ. Rerun after changing office sizes.
	public static class OfficeSurroundingsBuilder
	{
		public const string RegistryPath = "Assets/_Project/Settings/Resources/OfficeSurroundings.asset";
		private const string PrefabFolder = "Assets/_Project/Art/Offices/Surroundings";
		private const string MaterialFolder = "Assets/_Project/Art/Offices/Materials";
		private const string ContentPath = "Assets/_Project/Settings/Resources/ContentDefinitions.asset";
		private const string Industrial = "Assets/_Project/Art/Packs/kenney_city-kit-industrial_2.0/Models/FBX format";
		private const string Commercial = "Assets/_Project/Art/Packs/kenney_city-kit-commercial_2.1/Models/FBX format";

		private static readonly Dictionary<string, (Action<Scenery> Build, Color Backdrop)> Offices = new()
		{
			["garage"] = (BuildGarage, new Color32(247, 228, 196, 255)),
			["loft"] = (BuildLoft, new Color32(214, 234, 242, 255)),
			["studio"] = (BuildStudio, new Color32(221, 238, 224, 255)),
			["hq"] = (BuildHeadquarters, new Color32(214, 220, 242, 255))
		};

		[MenuItem("Tools/RD Corporation/Build Office Surroundings")]
		public static void BuildAll()
		{
			ContentRegistry content = LoadContent();
			EnsureFolder(PrefabFolder);
			EnsureFolder(MaterialFolder);
			Scene stage = EditorSceneManager.NewPreviewScene();
			List<OfficeSurroundingsEntry> entries = new();
			try
			{
				foreach (OfficeContentDefinition office in content.Offices)
				{
					if (!Offices.TryGetValue(office.Id, out (Action<Scenery> Build, Color Backdrop) recipe))
					{
						throw new ContentValidationException($"Office '{office.Id}' has no surroundings recipe.");
					}

					GameObject root = new(office.Id + " surroundings");
					SceneManager.MoveGameObjectToScene(root, stage);
					try
					{
						recipe.Build(new Scenery(root.transform, office.Width, office.Depth));
						string path = $"{PrefabFolder}/{office.Id}.prefab";
						GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
						if (!success)
						{
							throw new IOException($"Could not save office surroundings '{path}'.");
						}

						entries.Add(new OfficeSurroundingsEntry(office.Id, prefab, recipe.Backdrop));
					}
					finally
					{
						Object.DestroyImmediate(root);
					}
				}
			}
			finally
			{
				EditorSceneManager.ClosePreviewScene(stage);
			}

			OfficeSurroundingsRegistry registry = AssetDatabase.LoadAssetAtPath<OfficeSurroundingsRegistry>(RegistryPath);
			if (registry == null)
			{
				registry = ScriptableObject.CreateInstance<OfficeSurroundingsRegistry>();
				AssetDatabase.CreateAsset(registry, RegistryPath);
			}

			registry.SetEntries(entries);
			EditorUtility.SetDirty(registry);
			AssetDatabase.SaveAssets();
			Validate();
		}

		[MenuItem("Tools/RD Corporation/Validate Office Surroundings")]
		public static void Validate()
		{
			OfficeSurroundingsRegistry registry = AssetDatabase.LoadAssetAtPath<OfficeSurroundingsRegistry>(RegistryPath) ??
				throw new ContentValidationException($"Office surroundings registry '{RegistryPath}' is missing.");
			IReadOnlyList<string> errors = registry.Validate(LoadContent());
			if (errors.Count > 0)
			{
				throw new ContentValidationException("Office surroundings are invalid:\n" + string.Join("\n", errors));
			}

			Debug.Log($"Office surroundings are valid: {registry.Entries.Count} offices.");
		}

		private static ContentRegistry LoadContent()
		{
			ContentDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<ContentDefinitionsAsset>(ContentPath) ??
				throw new ContentValidationException($"Content definitions asset '{ContentPath}' is missing.");
			return asset.Validate();
		}

		private static void EnsureFolder(string folder)
		{
			if (AssetDatabase.IsValidFolder(folder))
			{
				return;
			}

			string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
			EnsureFolder(parent);
			AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
		}

		// Early-era start: concrete yard, a service road and low workshops, containers and a water tower.
		private static void BuildGarage(Scenery scene)
		{
			scene.Lot("concrete", new Color32(201, 187, 164, 255));
			scene.Road("asphalt", new Color32(88, 84, 80, 255));
			scene.Row(Industrial, new[] { "building-a", "building-c", "building-e", "building-g" }, 2.6f, 3.4f);
			scene.Place(Industrial, "water-tower", new Vector3(-2.4f, 0, scene.Depth + 4.6f), 4.6f, 2.4f, 0);
			scene.Place(Industrial, "chimney-large", new Vector3(scene.Width * 0.55f, 0, scene.Depth + 6.4f), 5.5f, 1.4f, 0);
			scene.Place(Industrial, "shipping-container-a", new Vector3(-2.1f, 0, 1.4f), 1.4f, 2.6f, 90);
			scene.Place(Industrial, "shipping-container-b", new Vector3(-2.1f, 0, 3.4f), 1.4f, 2.6f, 90);
			scene.Place(Industrial, "shipping-container-c", new Vector3(-2.1f, 1.4f, 2.4f), 1.4f, 2.6f, 90);
			scene.Place(Industrial, "detail-tank", new Vector3(-2.2f, 0, scene.Depth - 0.6f), 1.6f, 1.4f, 0);
		}

		// Professional era: paved sidewalk, a shopping street with awnings and parasols.
		private static void BuildLoft(Scenery scene)
		{
			scene.Lot("paving", new Color32(216, 205, 187, 255));
			scene.Road("asphalt", new Color32(88, 84, 80, 255));
			scene.Row(Commercial, new[] { "building-a", "building-b", "building-c", "building-d", "building-e" }, 3.2f, 4.4f);
			scene.Row(Commercial, new[] { "low-detail-building-a", "low-detail-building-c", "low-detail-building-e" }, 4.6f, 6f, 4.2f);
			scene.Place(Commercial, "detail-parasol-a", new Vector3(-2f, 0, 1.6f), 1.5f, 1.4f, 0);
			scene.Place(Commercial, "detail-parasol-b", new Vector3(-2f, 0, 3.8f), 1.5f, 1.4f, 0);
			scene.Place(Commercial, "detail-awning-wide", new Vector3(-2.2f, 0, scene.Depth - 1f), 1.2f, 2.2f, 90);
		}

		// Professional/hybrid studio: green park edge in front of a taller business block.
		private static void BuildStudio(Scenery scene)
		{
			scene.Lot("grass", new Color32(150, 196, 128, 255));
			scene.Road("asphalt", new Color32(88, 84, 80, 255));
			scene.Row(Commercial, new[] { "building-g", "building-h", "building-i", "building-j", "building-k", "building-l" }, 4f, 5.2f);
			scene.Row(Commercial, new[] { "building-skyscraper-a", "building-skyscraper-b", "building-skyscraper-c" }, 8f, 9.5f, 4.6f);
			scene.Place(Commercial, "detail-parasol-a", new Vector3(-2f, 0, 2f), 1.5f, 1.4f, 0);
			scene.Place(Industrial, "solar-panel-landscape-group", new Vector3(-2.2f, 0, scene.Depth - 2f), 0.9f, 2.6f, 90);
		}

		// Late game: a skyline of towers with clean energy on the campus edge.
		private static void BuildHeadquarters(Scenery scene)
		{
			scene.Lot("grass", new Color32(150, 196, 128, 255));
			scene.Road("asphalt", new Color32(88, 84, 80, 255));
			scene.Row(Commercial, new[] { "building-skyscraper-a", "building-skyscraper-b", "building-skyscraper-c", "building-skyscraper-d",
				"building-skyscraper-e" }, 8f, 11f);
			scene.Place(Industrial, "windmill", new Vector3(-3f, 0, scene.Depth + 2f), 6f, 2.4f, 0);
			scene.Place(Industrial, "solar-panel-landscape-group", new Vector3(-2.2f, 0, 2.5f), 0.9f, 2.6f, 90);
			scene.Place(Industrial, "solar-panel-landscape-group", new Vector3(-2.2f, 0, 6f), 0.9f, 2.6f, 90);
		}

		private sealed class Scenery
		{
			private const float GroundTop = -0.5f;
			private readonly Transform _root;

			public Scenery(Transform root, int width, int depth)
			{
				_root = root;
				Width = width;
				Depth = depth;
			}

			public int Width { get; }
			public int Depth { get; }

			// The lot sits below the room plinth so the office still reads as a raised diorama.
			public void Lot(string material, Color color) => Box("Lot", new Vector3(Width / 2f - 0.5f, GroundTop - 0.06f, Depth / 2f + 2.2f),
				new Vector3(Width + 7f, 0.12f, Depth + 9.4f), material, color);

			public void Road(string material, Color color)
			{
				Box("Road", new Vector3(Width / 2f - 0.5f, GroundTop + 0.005f, Depth + 1.5f), new Vector3(Width + 7f, 0.02f, 1.6f), material, color);
				for (float x = -3f; x < Width + 3f; x += 1.6f)
				{
					Box("Road line", new Vector3(x, GroundTop + 0.02f, Depth + 1.5f), new Vector3(0.7f, 0.01f, 0.08f), "road-line",
						new Color32(242, 226, 178, 255));
				}
			}

			// A street row behind the road; models are fitted to a random-free, height-graded rhythm.
			public void Row(string folder, IReadOnlyList<string> models, float minHeight, float maxHeight, float extraDepth = 0f)
			{
				float span = Width + 5f;
				float slot = span / models.Count;
				for (int index = 0; index < models.Count; index++)
				{
					float height = Mathf.Lerp(minHeight, maxHeight, (index * 7 % models.Count) / (float)Math.Max(1, models.Count - 1));
					Vector3 position = new(-3f + slot * (index + 0.5f), 0, Depth + 3.8f + extraDepth);
					Place(folder, models[index], position, height, slot * 0.86f, 180);
				}
			}

			// Fits a model into a footprint of size x size and the given height, standing on the lot at the base point.
			public void Place(string folder, string model, Vector3 basePoint, float height, float size, float yaw)
			{
				string path = $"{folder}/{model}.fbx";
				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path) ??
					throw new FileNotFoundException($"Scenery model '{path}' is missing.");
				GameObject instance = Object.Instantiate(source, _root, false);
				instance.name = model;
				instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
				Bounds bounds = MeasuredBounds(instance.transform);
				float scale = Mathf.Min(height / bounds.size.y, size / Mathf.Max(bounds.size.x, bounds.size.z));
				instance.transform.localScale *= scale;
				bounds = MeasuredBounds(instance.transform);
				Vector3 target = basePoint + new Vector3(0, GroundTop, 0);
				instance.transform.localPosition += target - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
				foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
					Object.DestroyImmediate(collider);
			}

			private void Box(string name, Vector3 center, Vector3 size, string material, Color color)
			{
				GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
				Object.DestroyImmediate(box.GetComponent<Collider>());
				box.name = name;
				box.transform.SetParent(_root, false);
				box.transform.localPosition = center;
				box.transform.localScale = size;
				box.GetComponent<Renderer>().sharedMaterial = Material(material, color);
			}

			private Bounds MeasuredBounds(Transform part)
			{
				FurnitureViewRegistry.TryGetMeshBounds(_root, part, out Bounds bounds);
				return bounds;
			}

			private static Material Material(string name, Color color)
			{
				string path = $"{MaterialFolder}/{name}.mat";
				Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
				if (material == null)
				{
					material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
					AssetDatabase.CreateAsset(material, path);
				}

				material.SetColor("_BaseColor", color);
				material.SetFloat("_Smoothness", 0.15f);
				EditorUtility.SetDirty(material);
				return material;
			}
		}
	}
}
