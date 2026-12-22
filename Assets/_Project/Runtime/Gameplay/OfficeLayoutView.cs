using System.Collections.Generic;
using System.Linq;
using RD.Foundation.Spatial;
using UnityEngine;

namespace RD.Corporation
{
	internal sealed class OfficeLayoutView
	{
		private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
		private readonly Transform _root;
		private readonly Dictionary<FurnitureKind, GameObject> _templates;
		private readonly FurnitureViewRegistry _views = FurnitureViewRegistry.Load();
		private readonly OfficeSurroundingsRegistry _surroundings = OfficeSurroundingsRegistry.Load();
		private GameObject _scenery;
		private string _sceneryOfficeId;
		private readonly Dictionary<int, GameObject> _placed = new();
		private readonly Dictionary<int, GameObject> _workers = new();
		private readonly Material _accent;
		private readonly Dictionary<int, (AnimationClip Idle, AnimationClip Sitting)> _employeePoses = new();
		private readonly List<GameObject> _markers = new();
		private readonly MaterialPropertyBlock _tint = new();
		private string _placement;
		private int _columns = OfficeGrid.Width;
		private int _depth = OfficeGrid.Depth;
		private GameObject _annex;
		private GameObject _ghost;

		public OfficeLayoutView(GameObject qaStand)
		{
			Transform office = qaStand.transform.parent;
			_root = new GameObject("Office layout").transform;
			_root.SetParent(office, false);
			_templates = new Dictionary<FurnitureKind, GameObject>
			{
				[FurnitureKind.Desk] = office.Find("Developer desk").gameObject,
				[FurnitureKind.QaStand] = qaStand,
				[FurnitureKind.MeetingTable] = office.Find("tableCoffeeSquare").gameObject,
				[FurnitureKind.Kitchen] = office.Find("bookcaseOpenLow").gameObject,
				[FurnitureKind.SupportDesk] = office.Find("Generalist desk").gameObject
			};
			_accent = office.Find("Office plinth").GetComponent<Renderer>().sharedMaterial;

			foreach (GameObject template in _templates.Values)
				template.SetActive(false);

			foreach (Transform item in office)
			{
				if (item.name is "Lounge rug" or "pottedPlant")
				{
					item.gameObject.SetActive(false);
				}
			}

			DressRearWall(office.Find("pottedPlant"));
		}

		private void DressRearWall(Transform plantTemplate)
		{
			GameObject pinboard = Primitive(
				PrimitiveType.Cube,
				_root,
				new Vector3(-2.85f, 1.73f, 2.94f),
				new Vector3(1.9f, 0.97f, 0.09f),
				new Color32(63, 108, 133, 255)
			);
			pinboard.name = "Production pinboard";
			Primitive(
				PrimitiveType.Cube,
				_root,
				new Vector3(-2.85f, 1.73f, 2.88f),
				new Vector3(1.76f, 0.83f, 0.06f),
				new Color32(185, 215, 222, 255)
			);
			Color32[] notes = { new(241, 190, 108, 255), new(222, 235, 248, 255), new(136, 192, 166, 255) };
			for (int index = 0; index < notes.Length; index++)
			{
				Primitive(
					PrimitiveType.Cube,
					_root,
					new Vector3(-3.41f + index * 0.56f, 1.78f, 2.83f),
					new Vector3(0.4f, 0.38f, 0.035f),
					notes[index]
				);
			}

			if (plantTemplate == null)
			{
				return;
			}

			GameObject shelf = Primitive(
				PrimitiveType.Cube,
				_root,
				new Vector3(3.74f, 1.12f, 2.77f),
				new Vector3(0.97f, 0.1f, 0.48f),
				new Color32(131, 154, 157, 255)
			);
			shelf.name = "Window-side shelf";
			Transform plant = Object.Instantiate(plantTemplate, _root, false);
			plant.name = "Shelf plant";
			plant.localPosition = new Vector3(3.74f, 1.17f, 2.75f);
			plant.localScale *= 0.62f;
			plant.gameObject.SetActive(true);
		}

		// Backdrop colour of the current office's surroundings, or null when the office has none.
		public Color? Backdrop { get; private set; }

		public void Render(CompanyQuerySnapshot state, CompanyAdvanceSnapshot report)
		{
			_columns = state.OfficeColumns;
			_depth = state.OfficeDepth;
			RenderSurroundings(state.OfficeId);
			if (state.ShowsLegacyAnnex && _annex == null)
			{
				RenderAnnex();
			}
			else if (!state.ShowsLegacyAnnex && _annex != null)
			{
				_annex.SetActive(false);
				OwnedObjects.Destroy(_annex);
				_annex = null;
			}

			RemoveMissing(_placed, state.Furniture.Select(item => item.Id));
			foreach (CompanyFurnitureSnapshot item in state.Furniture)
			{
				if (!_placed.TryGetValue(item.Id, out GameObject model))
				{
					(int baseWidth, int baseDepth) = item.Rotation % 2 == 0 ? (item.Width, item.Depth) : (item.Depth, item.Width);
					model = CreateModel(item.Kind, item.PrefabId, baseWidth, baseDepth);
					_placed.Add(item.Id, model);
				}

				model.transform.localPosition = Cell(item.X + (item.Width - 1) / 2f, item.Z + (item.Depth - 1) / 2f);
				model.transform.localRotation = Quaternion.Euler(0, item.Rotation * 90, 0);
			}

			RemoveMissing(_workers, state.Employees.Select(item => item.Id));
			foreach (CompanyEmployeeSnapshot worker in state.Employees)
			{
				if (!_workers.TryGetValue(worker.Id, out GameObject figure))
				{
					figure = CreateWorker(worker);
					_workers.Add(worker.Id, figure);
				}

				CompanyFurnitureSnapshot desk = state.Furniture.FirstOrDefault(item => item.Id == worker.DeskId);
				bool active = report.Workers.Any(item => item.EmployeeId == worker.Id);
				Vector3 offset = active ? new Vector3(0, 0, -0.27f) : new Vector3(0.31f, 0, -0.37f);
				figure.transform.localPosition = desk.Id == 0
					? Cell(state.OfficeEntrance.X, state.OfficeEntrance.Z) + new Vector3((worker.Id % 3 - 1) * 0.22f, 0, -0.36f)
					: Cell(desk.X, desk.Z) + Quaternion.Euler(0, desk.Rotation * 90, 0) * offset;
				float facing = desk.Id == 0 ? 180f : active ? desk.Rotation * 90 : 144f + (worker.Id % 3 - 1) * 18f;
				figure.transform.localRotation = Quaternion.Euler(0, facing, 0);
				Transform character = figure.transform.Find("Character model");
				_employeePoses.TryGetValue(worker.Id, out (AnimationClip Idle, AnimationClip Sitting) poses);
				AnimationClip pose = active ? poses.Sitting ?? poses.Idle : poses.Idle;
				if (character != null && pose != null)
				{
					pose.SampleAnimation(character.gameObject, active ? pose.length * 0.85f : 0f);
				}
				else
				{
					figure.transform.localScale = active ? Vector3.one : new Vector3(0.9f, 0.9f, 0.9f);
				}
			}
		}

		public Vector3 EmployeeStatusAnchor(int id)
		{
			Transform figure = _workers[id].transform;
			return figure.position + Vector3.up * 1.14f;
		}

		public void ShowPlacement(FurnitureState item, PlacementIssue issue)
		{
			ShowPlacement(item, issue, System.Array.Empty<(int, int)>());
		}

		public void ShowPlacement(FurnitureState item, PlacementIssue issue, IReadOnlyList<(int X, int Z)> route)
		{
			if (item == null)
			{
				ShowPlacement(null, null, issue, route);
				return;
			}

			(int width, int depth, GridCell? approach) = OfficeGrid.Footprint(item, null);
			ShowPlacement(item, new CompanyFootprintSnapshot(item.X, item.Z, width, depth, approach), issue, route);
		}

		// Draws the ghost cells, route and approach from the footprint the session reported for this office.
		public void ShowPlacement(
			FurnitureState item,
			CompanyFootprintSnapshot? footprint,
			PlacementIssue issue,
			IReadOnlyList<(int X, int Z)> route
		)
		{
			string key = item == null
				? null
				: $"{item.Kind}:{footprint?.PrefabId}:{item.X}:{item.Z}:{item.Rotation}:{issue}/{string.Join(",", route)}";
			if (_placement == key)
			{
				return;
			}

			_placement = key;
			foreach (GameObject marker in _markers)
				OwnedObjects.Destroy(marker);

			_markers.Clear();
			OwnedObjects.Destroy(_ghost);
			_ghost = null;
			if (item == null)
			{
				return;
			}

			Color color = issue == PlacementIssue.Valid
				? new Color(0.31f, 0.71f, 0.56f)
				: new Color(0.90f, 0.30f, 0.20f);
			CompanyFootprintSnapshot cells = footprint ?? default;
			for (int x = cells.X; x < cells.X + cells.Width; x++)
			for (int z = cells.Z; z < cells.Z + cells.Depth; z++)
			{
				if (x >= 0 && x < _columns && z >= 0 && z < _depth)
				{
					Mark(x, z, color, 0.92f);
				}
			}

			int approachX = cells.Approach?.X ?? -1;
			int approachZ = cells.Approach?.Z ?? -1;
			foreach ((int x, int z) in route)
			{
				if ((x, z) != (approachX, approachZ))
				{
					Mark(x, z, new Color(0.86f, 0.72f, 0.36f), 0.15f);
				}
			}

			if (cells.Approach.HasValue &&
				approachX >= 0 &&
				approachX < _columns &&
				approachZ >= 0 &&
				approachZ < _depth)
			{
				Mark(approachX, approachZ, color, 0.28f);
			}

			ShowGhost(cells, item.Rotation, color);
		}

		// A tinted copy of the definition prefab. It has no colliders, so it can never intercept picking of its own cells.
		private void ShowGhost(CompanyFootprintSnapshot cells, int rotation, Color color)
		{
			if (_views == null || cells.PrefabId == null || !_views.TryGetPrefab(cells.PrefabId, out GameObject prefab))
			{
				return;
			}

			_ghost = Object.Instantiate(prefab, _root, false);
			_ghost.name = "Placement ghost";
			foreach (Collider collider in _ghost.GetComponentsInChildren<Collider>(true))
			{
				collider.enabled = false;
				OwnedObjects.Destroy(collider);
			}

			foreach (Transform part in _ghost.GetComponentsInChildren<Transform>(true))
				part.gameObject.layer = 2;

			foreach (Renderer renderer in _ghost.GetComponentsInChildren<Renderer>())
			{
				Material[] materials = renderer.sharedMaterials;
				for (int index = 0; index < materials.Length; index++)
				{
					Color source = materials[index] != null && materials[index].HasProperty(BaseColor)
						? materials[index].GetColor(BaseColor)
						: Color.white;
					_tint.SetColor(BaseColor, Color.Lerp(source, color, 0.55f));
					renderer.SetPropertyBlock(_tint, index);
				}

				renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			}

			_tint.Clear();
			_ghost.transform.localPosition = Cell(cells.X + (cells.Width - 1) / 2f, cells.Z + (cells.Depth - 1) / 2f) + Vector3.up * 0.02f;
			_ghost.transform.localRotation = Quaternion.Euler(0, rotation * 90, 0);
		}

		private void RenderSurroundings(string officeId)
		{
			if (_sceneryOfficeId == officeId && (_scenery != null || officeId == null))
			{
				return;
			}

			_sceneryOfficeId = officeId;
			OwnedObjects.Destroy(_scenery);
			_scenery = null;
			Backdrop = null;
			OfficeSurroundingsEntry entry = officeId == null ? null : _surroundings?.Find(officeId);
			if (entry?.Prefab == null)
			{
				return;
			}

			_scenery = Object.Instantiate(entry.Prefab, _root, false);
			_scenery.name = "Office surroundings";
			// Grid space starts at the outer corner of cell (0, 0).
			_scenery.transform.localPosition = Cell(-0.5f, -0.5f);
			Backdrop = entry.Backdrop;
		}

		private void RenderAnnex()
		{
			_annex = new GameObject("Office annex");
			Transform room = _annex.transform;
			room.SetParent(_root, false);
			Primitive(
				PrimitiveType.Cube,
				room,
				new Vector3(6, -0.31f, 0),
				new Vector3(3, 0.52f, 6.15f),
				new Color(0.15f, 0.28f, 0.30f)
			);
			for (int x = OfficeGrid.Width; x < _columns; x++)
			for (int z = 0; z < _depth; z++)
			{
				Color tile = (x + z) % 3 == 0 ? new Color(0.55f, 0.50f, 0.36f) : new Color(0.72f, 0.64f, 0.45f);
				Primitive(
					PrimitiveType.Cube,
					room,
					Cell(x, z) + Vector3.down * 0.065f,
					new Vector3(0.98f, 0.13f, 0.98f),
					tile
				);
			}

			Color wall = new(0.58f, 0.71f, 0.68f);
			Primitive(PrimitiveType.Cube, room, new Vector3(6, 1.2f, 3.08f), new Vector3(3, 2.4f, 0.2f), wall);
			Primitive(PrimitiveType.Cube, room, new Vector3(4.5f, 0.38f, -2), new Vector3(0.12f, 0.76f, 2), wall);
			Primitive(PrimitiveType.Cube, room, new Vector3(4.5f, 0.38f, 2), new Vector3(0.12f, 0.76f, 2), wall);
		}

		private GameObject CreateModel(FurnitureKind kind, string prefabId, int width, int depth)
		{
			string name = kind == FurnitureKind.QaStand ? "QA stand" : kind.ToString();
			if (_views != null && prefabId != null && _views.TryGetPrefab(prefabId, out GameObject prefab))
			{
				// Definition prefabs are authored to the footprint with the pivot at its centre, so no fitting is needed.
				GameObject view = Object.Instantiate(prefab, _root, false);
				view.name = name;
				return view;
			}

			GameObject anchor = new(name);
			anchor.transform.SetParent(_root, false);
			if (!_templates.TryGetValue(kind, out GameObject template))
			{
				CreateFixture(kind, anchor.transform);
				return anchor;
			}

			GameObject model = Object.Instantiate(template, anchor.transform, false);
			model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
			model.SetActive(true);
			Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
			Bounds bounds = renderers[0].bounds;
			foreach (Renderer renderer in renderers)
				bounds.Encapsulate(renderer.bounds);

			float scale = Mathf.Min(0.91f * width / bounds.size.x, 0.91f * depth / bounds.size.z);
			model.transform.localScale *= scale;
			Vector3 offset =
				anchor.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
			model.transform.localPosition = -offset * scale;
			return anchor;
		}

		private void CreateFixture(FurnitureKind kind, Transform parent)
		{
			Color dark = new(0.20f, 0.34f, 0.35f);
			Color sea = new(0.30f, 0.61f, 0.60f);
			Color oak = new(0.76f, 0.57f, 0.35f);
			Color light = new(0.84f, 0.78f, 0.62f);

			void Box(float x, float y, float z, float width, float height, float depth, Color color) => Primitive(
				PrimitiveType.Cube,
				parent,
				new Vector3(x, y, z),
				new Vector3(width, height, depth),
				color
			);

			switch (kind)
			{
				case FurnitureKind.PlanningBoard:
					Box(-0.7f, 0.42f, 0.2f, 0.08f, 0.84f, 0.3f, dark);
					Box(0.7f, 0.42f, 0.2f, 0.08f, 0.84f, 0.3f, dark);
					Box(0, 0.76f, 0.2f, 1.7f, 0.62f, 0.12f, light);
					for (int index = 0; index < 3; index++)
					{
						Box(
							-0.47f + index * 0.44f,
							0.77f + (index % 2) * 0.12f,
							0.13f,
							0.19f,
							0.14f,
							0.02f,
							index == 1 ? oak : sea
						);
					}
					break;

				case FurnitureKind.QuietBooth:
					Box(0, 0.59f, 0.69f, 0.88f, 1.18f, 0.14f, sea);
					Box(-0.37f, 0.59f, 0.03f, 0.14f, 1.18f, 1.33f, sea);
					Box(0.37f, 0.59f, 0.03f, 0.14f, 1.18f, 1.33f, sea);
					Box(0, 0.33f, 0.27f, 0.62f, 0.13f, 0.62f, oak);
					break;

				case FurnitureKind.AutomationRack:
					Box(0, 0.54f, 0, 0.71f, 1.08f, 0.62f, dark);
					for (int index = 0; index < 4; index++)
						Box(-0.12f, 0.19f + index * 0.21f, -0.32f, 0.32f, 0.055f, 0.03f, sea);
					break;

				case FurnitureKind.Archive:
					Box(0, 0.47f, 0.12f, 0.83f, 0.94f, 1.54f, oak);
					for (int index = 0; index < 3; index++)
						Box(0, 0.2f + index * 0.27f, -0.67f, 0.52f, 0.09f, 0.07f, light);
					break;

				case FurnitureKind.CoffeeCart:
					Box(0, 0.34f, 0, 0.69f, 0.62f, 0.68f, oak);
					Box(0, 0.68f, 0, 0.78f, 0.09f, 0.77f, light);
					Box(0.13f, 0.83f, 0.12f, 0.28f, 0.23f, 0.29f, dark);
					break;

				case FurnitureKind.ClientCounter:
					Box(0, 0.37f, 0, 0.72f, 0.74f, 1.67f, sea);
					Box(0, 0.78f, 0, 0.87f, 0.09f, 1.79f, oak);
					Box(0.03f, 0.94f, 0.40f, 0.42f, 0.21f, 0.09f, dark);
					break;

				default:
					Box(0, 0.42f, 0, 0.92f, 0.84f, 0.18f, sea);
					break;
			}
		}

		private GameObject CreateWorker(CompanyEmployeeSnapshot worker)
		{
			GameObject figure = new($"Employee {worker.Id}");
			figure.transform.SetParent(_root, false);
			if (TryCreateCharacter(worker.Id, worker.DefinitionId, figure.transform))
			{
				return figure;
			}

			Color shirt = worker.Role switch
			{
				EmployeeRole.QA => new Color(0.43f, 0.75f, 0.89f),
				EmployeeRole.Designer => new Color(0.75f, 0.61f, 0.88f),
				EmployeeRole.SupportSpecialist => new Color(0.90f, 0.77f, 0.44f),
				EmployeeRole.Programmer => new Color(0.85f, 0.50f, 0.31f),
				_ => new Color(0.35f, 0.67f, 0.55f)
			};
			Primitive(
				PrimitiveType.Capsule,
				figure.transform,
				new Vector3(0, 0.42f, 0),
				new Vector3(0.23f, 0.15f, 0.20f),
				shirt
			);
			Primitive(
				PrimitiveType.Sphere,
				figure.transform,
				new Vector3(0, 0.64f, 0),
				new Vector3(0.19f, 0.22f, 0.19f),
				new Color(0.87f, 0.66f, 0.49f)
			);
			return figure;
		}

		private bool TryCreateCharacter(int employeeId, int definitionId, Transform parent)
		{
			string path = "OfficeCast/" +
				(definitionId switch
				{
					1 => "Female_Casual",
					2 => "Male_Shirt",
					3 => "Female_Alternative",
					4 => "Male_Casual",
					5 => "Male_LongSleeve",
					6 => "Female_Dress",
					_ => "Male_Suit"
				});
			GameObject source = Resources.Load<GameObject>(path);
			if (source == null)
			{
				return false;
			}

			AnimationClip[] clips = Resources.LoadAll<AnimationClip>(path);
			_employeePoses[employeeId] =
				(clips.FirstOrDefault(clip => clip.name.EndsWith("Idle", System.StringComparison.OrdinalIgnoreCase)),
					clips.FirstOrDefault(clip => clip.name.EndsWith(
							"SitDown",
							System.StringComparison.OrdinalIgnoreCase
						)
					));
			GameObject model = Object.Instantiate(source, parent, false);
			model.name = "Character model";
			Renderer[] meshes = model.GetComponentsInChildren<Renderer>();
			if (meshes.Length == 0)
			{
				OwnedObjects.Destroy(model);
				return false;
			}

			Bounds bounds = meshes[0].bounds;
			foreach (Renderer renderer in meshes)
			{
				bounds.Encapsulate(renderer.bounds);
				Material[] imported = renderer.sharedMaterials;
				Color[] palette = imported.Select(material => EmployeeColor(definitionId, material)).ToArray();
				renderer.sharedMaterials = imported.Select(_ => _accent).ToArray();
				for (int index = 0; index < palette.Length; index++)
				{
					_tint.SetColor(BaseColor, palette[index]);
					renderer.SetPropertyBlock(_tint, index);
				}
			}

			// Leave enough clearance around a one-cell workstation.
			float scale = 1.02f / Mathf.Max(bounds.size.y, 0.01f);
			Vector3 pivot = parent.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
			model.transform.localScale *= scale;
			model.transform.localPosition = -pivot * scale;
			_tint.Clear();
			return true;
		}

		private static Color EmployeeColor(int employeeId, Material material)
		{
			if (material == null)
			{
				return Color.white;
			}

			if (material.name == "Skin")
			{
				return employeeId switch
				{
					1 or 5 => new Color32(231, 170, 125, 255),
					2 or 6 => new Color32(158, 99, 69, 255),
					3 or 7 => new Color32(211, 141, 102, 255),
					_ => new Color32(190, 126, 90, 255)
				};
			}

			if (material.name.StartsWith("Shirt", System.StringComparison.OrdinalIgnoreCase))
			{
				return employeeId switch
				{
					1 => new Color32(196, 112, 88, 255),
					2 => new Color32(64, 143, 132, 255),
					3 => new Color32(152, 118, 174, 255),
					4 => new Color32(208, 151, 75, 255),
					5 => new Color32(95, 133, 177, 255),
					6 => new Color32(187, 115, 137, 255),
					_ => material.color
				};
			}

			return material.color;
		}

		private void Mark(int x, int z, Color color, float width)
		{
			GameObject marker = Primitive(
				PrimitiveType.Cube,
				_root,
				Cell(x, z) + Vector3.up * 0.026f,
				new Vector3(width, 0.016f, width),
				color
			);
			_markers.Add(marker);
		}

		private GameObject Primitive(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
		{
			GameObject model = GameObject.CreatePrimitive(type);
			model.transform.SetParent(parent, false);
			model.transform.localPosition = position;
			model.transform.localScale = scale;
			OwnedObjects.Destroy(model.GetComponent<Collider>());
			Renderer renderer = model.GetComponent<Renderer>();
			renderer.sharedMaterial = _accent;
			_tint.SetColor(BaseColor, color);
			renderer.SetPropertyBlock(_tint);
			return model;
		}

		private static Vector3 Cell(float x, float z) => new(x - 4, 0, z - 2.5f);

		private static void RemoveMissing(Dictionary<int, GameObject> map, IEnumerable<int> remaining)
		{
			HashSet<int> ids = remaining.ToHashSet();
			foreach (int id in map.Keys.Where(id => !ids.Contains(id)).ToArray())
			{
				OwnedObjects.Destroy(map[id]);
				map.Remove(id);
			}
		}
	}
}