using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RD.Corporation.Editor
{
	// Builds the furniture view prefabs from the Kenney furniture pack and the office palette so that every demo
	// definition has a footprint-sized view with a picking collider and anchors. Rerun after changing a footprint.
	public static class FurnitureViewBuilder
	{
		public const string RegistryPath = "Assets/_Project/Settings/Resources/FurnitureViews.asset";
		private const string PrefabFolder = "Assets/_Project/Art/Furniture/Prefabs";
		private const string ContentPath = "Assets/_Project/Settings/Resources/ContentDefinitions.asset";
		private const string ModelFolder = "Assets/_Project/Art/Packs/KenneyFurniture";
		private const string PaletteFolder = "Assets/_Project/Art/Packs/OfficePalette";

		private static readonly Dictionary<string, Action<ViewParts>> Builders = new()
		{
			["furniture.desk"] = BuildDesk,
			["furniture.dev_workstation"] = BuildWorkstation,
			["furniture.qa_stand"] = BuildQaStand,
			["furniture.meeting_table"] = BuildMeetingTable,
			["furniture.planning_board"] = BuildPlanningBoard,
			["furniture.kitchen"] = BuildKitchen,
			["furniture.partition"] = BuildPartition,
			["furniture.sofa"] = BuildSofa,
			["furniture.plant"] = BuildPlant,
			["furniture.training"] = BuildTraining
		};

		[MenuItem("Tools/RD Corporation/Build Furniture Views")]
		public static void BuildAll()
		{
			ContentRegistry content = LoadContent();
			EnsureFolder(PrefabFolder);
			Scene stage = EditorSceneManager.NewPreviewScene();
			List<FurnitureViewEntry> entries = new();
			try
			{
				foreach ((string prefabId, Action<ViewParts> build) in Builders)
				{
					FurnitureContentDefinition definition = content.Furniture.FirstOrDefault(item => item.PrefabId == prefabId) ??
						throw new ContentValidationException($"No furniture definition uses prefab ID '{prefabId}'.");
					GameObject prefab = BuildPrefab(stage, definition, build);
					entries.Add(new FurnitureViewEntry(prefabId, prefab));
				}
			}
			finally
			{
				EditorSceneManager.ClosePreviewScene(stage);
			}

			FurnitureViewRegistry registry = AssetDatabase.LoadAssetAtPath<FurnitureViewRegistry>(RegistryPath);
			if (registry == null)
			{
				registry = ScriptableObject.CreateInstance<FurnitureViewRegistry>();
				AssetDatabase.CreateAsset(registry, RegistryPath);
			}

			registry.SetEntries(entries);
			EditorUtility.SetDirty(registry);
			AssetDatabase.SaveAssets();
			Validate();
		}

		[MenuItem("Tools/RD Corporation/Validate Furniture Views")]
		public static void Validate()
		{
			FurnitureViewRegistry registry = AssetDatabase.LoadAssetAtPath<FurnitureViewRegistry>(RegistryPath) ??
				throw new ContentValidationException($"Furniture view registry '{RegistryPath}' is missing.");
			IReadOnlyList<string> errors = registry.Validate(LoadContent());
			if (errors.Count > 0)
			{
				throw new ContentValidationException("Furniture views are invalid:\n" + string.Join("\n", errors));
			}

			Debug.Log($"Furniture views are valid: {registry.Entries.Count} prefabs.");
		}

		private static ContentRegistry LoadContent()
		{
			ContentDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<ContentDefinitionsAsset>(ContentPath) ??
				throw new ContentValidationException($"Content definitions asset '{ContentPath}' is missing.");
			return asset.Validate();
		}

		private static GameObject BuildPrefab(Scene stage, FurnitureContentDefinition definition, Action<ViewParts> build)
		{
			GameObject root = new(definition.Id);
			SceneManager.MoveGameObjectToScene(root, stage);
			try
			{
				Transform visual = new GameObject(FurnitureViewRegistry.VisualName).transform;
				visual.SetParent(root.transform, false);
				ViewParts parts = new(visual);
				build(parts);

				if (!FurnitureViewRegistry.TryGetMeshBounds(root.transform, visual, out Bounds bounds))
				{
					throw new ContentValidationException($"Furniture view '{definition.PrefabId}' produced no meshes.");
				}

				BoxCollider collider = root.AddComponent<BoxCollider>();
				collider.size = new Vector3(definition.Width, bounds.max.y, definition.Depth);
				collider.center = new Vector3(0, bounds.max.y / 2f, 0);

				if (definition.ApproachSide != FurnitureApproachSide.None)
				{
					Anchor(root.transform, FurnitureViewRegistry.ApproachAnchorName,
						FurnitureViewRegistry.ApproachPosition(definition.Width, definition.Depth));
				}
				if (parts.WorkAnchor.HasValue)
				{
					Anchor(root.transform, "WorkAnchor", parts.WorkAnchor.Value);
				}

				string path = $"{PrefabFolder}/{definition.Id}.prefab";
				GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
				if (!success)
				{
					throw new IOException($"Could not save furniture view '{path}'.");
				}

				return saved;
			}
			finally
			{
				Object.DestroyImmediate(root);
			}
		}

		private static void Anchor(Transform root, string name, Vector3 position)
		{
			Transform anchor = new GameObject(name).transform;
			anchor.SetParent(root, false);
			anchor.localPosition = position;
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

		// Desks face south: the worker sits on the -Z side facing the screen.
		private static void BuildDesk(ViewParts parts)
		{
			float top = parts.Model("desk", new Vector3(0, 0, 0.17f), new Vector3(0.88f, 0.8f, 0.5f), 180).max.y;
			parts.Model("computerScreen", new Vector3(0.04f, top, 0.3f), new Vector3(0.36f, 0.32f, 0.12f), 180);
			parts.Model("computerKeyboard", new Vector3(0.04f, top, 0.07f), new Vector3(0.3f, 0.04f, 0.1f), 180);
			parts.Model("lampRoundTable", new Vector3(-0.31f, top, 0.3f), new Vector3(0.14f, 0.28f, 0.14f), 0);
			parts.Model("chairDesk", new Vector3(0, 0, -0.27f), new Vector3(0.36f, 0.6f, 0.36f), 0);
			parts.WorkAnchor = new Vector3(0, 0, -0.27f);
		}

		private static void BuildWorkstation(ViewParts parts)
		{
			float top = parts.Model("desk", new Vector3(0, 0, 0.17f), new Vector3(0.88f, 0.8f, 0.5f), 180).max.y;
			parts.Model("computerScreen", new Vector3(-0.15f, top, 0.3f), new Vector3(0.3f, 0.3f, 0.12f), 195);
			parts.Model("computerScreen", new Vector3(0.17f, top, 0.3f), new Vector3(0.3f, 0.3f, 0.12f), 165);
			parts.Model("computerKeyboard", new Vector3(0.01f, top, 0.07f), new Vector3(0.3f, 0.04f, 0.1f), 180);
			parts.Box(new Vector3(0.36f, 0.18f, 0.32f), new Vector3(0.14f, 0.36f, 0.26f), "deep-teal");
			parts.Box(new Vector3(0.36f, 0.27f, 0.188f), new Vector3(0.08f, 0.03f, 0.01f), "blue-glass");
			parts.Model("chairDesk", new Vector3(0, 0, -0.27f), new Vector3(0.36f, 0.6f, 0.36f), 0);
			parts.WorkAnchor = new Vector3(0, 0, -0.27f);
		}

		// One cell for the test bench, one for the device table the tester walks around.
		private static void BuildQaStand(ViewParts parts)
		{
			parts.Box(new Vector3(0, 0.01f, 0), new Vector3(0.92f, 0.02f, 1.86f), "qa-accent");
			float top = parts.Model("desk", new Vector3(0, 0, 0.67f), new Vector3(0.88f, 0.8f, 0.5f), 180).max.y;
			parts.Model("computerScreen", new Vector3(0.12f, top, 0.8f), new Vector3(0.36f, 0.32f, 0.12f), 180);
			parts.Model("computerKeyboard", new Vector3(0.12f, top, 0.57f), new Vector3(0.3f, 0.04f, 0.1f), 180);
			parts.Box(new Vector3(-0.3f, top + 0.11f, 0.78f), new Vector3(0.16f, 0.22f, 0.16f), "deep-teal");
			parts.Model("chairDesk", new Vector3(0, 0, 0.22f), new Vector3(0.36f, 0.6f, 0.36f), 0);
			parts.Box(new Vector3(0, 0.27f, -0.55f), new Vector3(0.72f, 0.5f, 0.42f), "honey-oak");
			for (int index = 0; index < 3; index++)
			{
				parts.Box(new Vector3(-0.22f + index * 0.22f, 0.53f, -0.55f), new Vector3(0.12f, 0.02f, 0.2f),
					index == 1 ? "deep-teal" : "blue-glass");
			}
			parts.WorkAnchor = new Vector3(0, 0, 0.22f);
		}

		private static void BuildMeetingTable(ViewParts parts)
		{
			parts.Box(new Vector3(0, 0.72f, 0), new Vector3(1.3f, 0.06f, 0.92f), "honey-oak");
			foreach (float x in new[] { -0.56f, 0.56f })
			{
				foreach (float z in new[] { -0.36f, 0.36f })
					parts.Box(new Vector3(x, 0.345f, z), new Vector3(0.07f, 0.69f, 0.07f), "deep-teal");
			}
			parts.Box(new Vector3(-0.2f, 0.76f, -0.1f), new Vector3(0.3f, 0.02f, 0.22f), "blue-glass");
			parts.Box(new Vector3(0.3f, 0.79f, 0.12f), new Vector3(0.08f, 0.08f, 0.08f), "warm-plaster");
			foreach (float x in new[] { -0.36f, 0.36f })
			{
				parts.Model("chairDesk", new Vector3(x, 0, -0.74f), new Vector3(0.36f, 0.6f, 0.36f), 0);
				parts.Model("chairDesk", new Vector3(x, 0, 0.74f), new Vector3(0.36f, 0.6f, 0.36f), 180);
			}
		}

		private static void BuildPlanningBoard(ViewParts parts)
		{
			foreach (float x in new[] { -0.41f, 0.41f })
			{
				parts.Box(new Vector3(x, 0.02f, 0.1f), new Vector3(0.07f, 0.04f, 0.46f), "deep-teal");
				parts.Box(new Vector3(x, 0.66f, 0.1f), new Vector3(0.05f, 1.24f, 0.05f), "deep-teal");
			}

			parts.Box(new Vector3(0, 0.96f, 0.1f), new Vector3(0.86f, 0.62f, 0.04f), "warm-plaster");
			parts.Box(new Vector3(0, 0.62f, 0.05f), new Vector3(0.7f, 0.03f, 0.08f), "deep-teal");
			string[] notes = { "honey-oak", "woven-teal", "qa-accent", "light-oak", "honey-oak" };
			for (int index = 0; index < notes.Length; index++)
			{
				parts.Box(new Vector3(-0.3f + index * 0.15f, 0.88f + (index % 2) * 0.16f, 0.075f), new Vector3(0.11f, 0.1f, 0.01f),
					notes[index]);
			}
		}

		private static void BuildKitchen(ViewParts parts)
		{
			parts.Box(new Vector3(-0.23f, 0.41f, 0.13f), new Vector3(1.36f, 0.82f, 0.58f), "light-oak");
			parts.Box(new Vector3(-0.23f, 0.845f, 0.13f), new Vector3(1.4f, 0.05f, 0.62f), "warm-plaster");
			for (int index = 0; index < 3; index++)
				parts.Box(new Vector3(-0.68f + index * 0.45f, 0.42f, -0.165f), new Vector3(0.4f, 0.66f, 0.01f), "honey-oak");
			parts.Box(new Vector3(-0.23f, 1.12f, 0.425f), new Vector3(1.36f, 0.5f, 0.04f), "deep-teal");
			parts.Box(new Vector3(-0.66f, 1.02f, 0.22f), new Vector3(0.22f, 0.3f, 0.22f), "deep-teal");
			parts.Box(new Vector3(-0.66f, 0.9f, 0.08f), new Vector3(0.08f, 0.06f, 0.08f), "warm-plaster");
			parts.Box(new Vector3(-0.05f, 0.875f, 0.13f), new Vector3(0.42f, 0.02f, 0.32f), "blue-glass");
			parts.Box(new Vector3(0.71f, 0.78f, 0.1f), new Vector3(0.5f, 1.56f, 0.62f), "warm-plaster");
			parts.Box(new Vector3(0.71f, 1.08f, -0.215f), new Vector3(0.44f, 0.01f, 0.01f), "deep-teal");
			parts.Box(new Vector3(0.53f, 0.95f, -0.215f), new Vector3(0.03f, 0.3f, 0.01f), "deep-teal");
		}

		private static void BuildPartition(ViewParts parts)
		{
			foreach (float x in new[] { -0.4f, 0.4f })
				parts.Box(new Vector3(x, 0.02f, 0), new Vector3(0.08f, 0.04f, 0.38f), "deep-teal");
			parts.Box(new Vector3(0, 0.6f, 0), new Vector3(0.92f, 1.16f, 0.08f), "deep-teal");
			parts.Box(new Vector3(0, 0.82f, 0), new Vector3(0.78f, 0.56f, 0.1f), "blue-glass");
			parts.Box(new Vector3(0, 0.36f, 0), new Vector3(0.78f, 0.36f, 0.1f), "woven-teal");
		}

		private static void BuildSofa(ViewParts parts)
		{
			foreach (float x in new[] { -0.84f, 0.84f })
			{
				foreach (float z in new[] { -0.3f, 0.3f })
					parts.Box(new Vector3(x, 0.03f, z), new Vector3(0.06f, 0.06f, 0.06f), "deep-teal");
			}
			parts.Box(new Vector3(0, 0.2f, 0), new Vector3(1.82f, 0.28f, 0.74f), "woven-teal");
			parts.Box(new Vector3(0, 0.56f, 0.27f), new Vector3(1.82f, 0.46f, 0.2f), "woven-teal");
			foreach (float x in new[] { -0.86f, 0.86f })
				parts.Box(new Vector3(x, 0.42f, 0), new Vector3(0.16f, 0.16f, 0.74f), "woven-teal");
			foreach (float x in new[] { -0.39f, 0.39f })
				parts.Box(new Vector3(x, 0.39f, -0.06f), new Vector3(0.74f, 0.1f, 0.56f), "warm-plaster");
			parts.Box(new Vector3(-0.56f, 0.58f, 0.14f), new Vector3(0.28f, 0.24f, 0.08f), "honey-oak");
			parts.Box(new Vector3(0.58f, 0.57f, 0.14f), new Vector3(0.24f, 0.22f, 0.08f), "qa-accent");
		}

		private static void BuildPlant(ViewParts parts)
		{
			parts.Box(new Vector3(0, 0.03f, 0), new Vector3(0.62f, 0.06f, 0.62f), "light-oak");
			parts.Model("pottedPlant", new Vector3(0, 0.06f, 0), new Vector3(0.56f, 1.1f, 0.56f), 0);
		}

		// The learner sits at the front cell; the back cell holds the course screen and reading material.
		private static void BuildTraining(ViewParts parts)
		{
			parts.Box(new Vector3(0, 0.01f, -0.1f), new Vector3(0.86f, 0.02f, 1.5f), "woven-teal");
			float top = parts.Model("desk", new Vector3(0, 0, 0.67f), new Vector3(0.88f, 0.8f, 0.5f), 180).max.y;
			parts.Model("computerScreen", new Vector3(-0.08f, top, 0.8f), new Vector3(0.42f, 0.36f, 0.12f), 180);
			parts.Model("computerKeyboard", new Vector3(-0.08f, top, 0.57f), new Vector3(0.3f, 0.04f, 0.1f), 180);
			string[] books = { "honey-oak", "qa-accent", "deep-teal" };
			for (int index = 0; index < books.Length; index++)
			{
				parts.Box(new Vector3(0.3f, top + 0.025f + index * 0.05f, 0.72f), new Vector3(0.2f - index * 0.02f, 0.045f, 0.26f),
					books[index]);
			}
			parts.Model("chairDesk", new Vector3(0, 0, 0.22f), new Vector3(0.36f, 0.6f, 0.36f), 0);
			parts.Model("pottedPlant", new Vector3(-0.3f, 0, -0.62f), new Vector3(0.22f, 0.4f, 0.22f), 0);
			parts.WorkAnchor = new Vector3(0, 0, 0.22f);
		}

		private sealed class ViewParts
		{
			private readonly Transform _visual;
			private readonly Dictionary<string, Material> _materials = new();

			public ViewParts(Transform visual)
			{
				_visual = visual;
			}

			public Vector3? WorkAnchor { get; set; }

			public void Box(Vector3 center, Vector3 size, string material)
			{
				GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
				Object.DestroyImmediate(box.GetComponent<Collider>());
				box.name = material;
				box.transform.SetParent(_visual, false);
				box.transform.localPosition = center;
				box.transform.localScale = size;
				box.GetComponent<Renderer>().sharedMaterial = Material(material);
			}

			// Uniformly fits a Kenney model into the box and stands it on the given base point. Returns its root-space bounds.
			public Bounds Model(string name, Vector3 basePoint, Vector3 maxSize, float yaw)
			{
				string path = $"{ModelFolder}/{name}.fbx";
				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path) ??
					throw new FileNotFoundException($"Furniture model '{path}' is missing.");
				GameObject model = Object.Instantiate(source, _visual, false);
				model.name = name;
				model.transform.localPosition = Vector3.zero;
				model.transform.localRotation = Quaternion.Euler(0, yaw, 0);
				Transform root = _visual.parent;
				FurnitureViewRegistry.TryGetMeshBounds(root, model.transform, out Bounds bounds);
				float scale = Mathf.Min(maxSize.x / bounds.size.x, maxSize.y / bounds.size.y, maxSize.z / bounds.size.z);
				model.transform.localScale *= scale;
				FurnitureViewRegistry.TryGetMeshBounds(root, model.transform, out bounds);
				model.transform.localPosition += basePoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
				FurnitureViewRegistry.TryGetMeshBounds(root, model.transform, out bounds);
				return bounds;
			}

			private Material Material(string name)
			{
				if (_materials.TryGetValue(name, out Material material))
				{
					return material;
				}

				string path = $"{PaletteFolder}/{name}.mat";
				material = AssetDatabase.LoadAssetAtPath<Material>(path) ??
					throw new FileNotFoundException($"Palette material '{path}' is missing.");
				_materials.Add(name, material);
				return material;
			}
		}
	}

	public sealed class FurnitureViewBuildPreprocessor : IPreprocessBuildWithReport
	{
		public int callbackOrder => -900;

		public void OnPreprocessBuild(BuildReport report)
		{
			try
			{
				FurnitureViewBuilder.Validate();
			}
			catch (ContentValidationException exception)
			{
				throw new BuildFailedException(exception.Message);
			}
		}
	}
}
