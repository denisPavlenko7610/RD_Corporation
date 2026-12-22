using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RD.Corporation
{
	// Binds furniture definition prefab IDs to view prefabs. Prefabs are authored to the definition footprint at rotation 0:
	// the root pivot sits on the floor at the footprint centre, the front faces -Z, a BoxCollider covers the footprint and
	// items with an approach side carry an ApproachAnchor child on the approach cell. Gameplay never reads these values.
	[CreateAssetMenu(menuName = "RD Corporation/Furniture View Registry")]
	public sealed class FurnitureViewRegistry : ScriptableObject
	{
		public const string ResourcePath = "FurnitureViews";
		public const string VisualName = "Visual";
		public const string ApproachAnchorName = "ApproachAnchor";
		private const float Tolerance = 0.05f;

		[SerializeField] private List<FurnitureViewEntry> _entries = new();

		public IReadOnlyList<FurnitureViewEntry> Entries => _entries;

		public static FurnitureViewRegistry Load() => Resources.Load<FurnitureViewRegistry>(ResourcePath);

		public void SetEntries(IEnumerable<FurnitureViewEntry> entries)
		{
			_entries = entries?.ToList() ?? throw new ArgumentNullException(nameof(entries));
		}

		public bool TryGetPrefab(string prefabId, out GameObject prefab)
		{
			FurnitureViewEntry entry = _entries.FirstOrDefault(item => item.PrefabId == prefabId);
			prefab = entry?.Prefab;
			return prefab != null;
		}

		// Every demo definition needs a valid view; other definitions may fall back to a placeholder until they ship.
		public IReadOnlyList<string> Validate(ContentRegistry content)
		{
			if (content == null)
			{
				throw new ArgumentNullException(nameof(content));
			}

			List<string> errors = new();
			foreach (IGrouping<string, FurnitureViewEntry> duplicate in _entries.GroupBy(item => item.PrefabId).Where(group => group.Count() > 1))
				errors.Add($"Prefab ID '{duplicate.Key}' is registered {duplicate.Count()} times.");

			foreach (FurnitureViewEntry entry in _entries)
			{
				FurnitureContentDefinition definition = content.Furniture.FirstOrDefault(item => item.PrefabId == entry.PrefabId);
				if (definition == null)
				{
					errors.Add($"Prefab ID '{entry.PrefabId}' has no furniture definition.");
				}
				else if (entry.Prefab == null)
				{
					errors.Add($"Prefab ID '{entry.PrefabId}' has no prefab.");
				}
				else
				{
					errors.AddRange(ValidatePrefab(definition, entry.Prefab));
				}
			}

			foreach (FurnitureContentDefinition definition in content.Furniture.Where(item => item.Demo))
			{
				if (_entries.All(entry => entry.PrefabId != definition.PrefabId))
				{
					errors.Add($"Demo furniture '{definition.Id}' has no view for prefab ID '{definition.PrefabId}'.");
				}
			}

			return errors;
		}

		public static IEnumerable<string> ValidatePrefab(FurnitureContentDefinition definition, GameObject prefab)
		{
			string id = definition.PrefabId;
			Transform root = prefab.transform;
			if (root.localPosition != Vector3.zero || root.localRotation != Quaternion.identity || root.localScale != Vector3.one)
			{
				yield return $"'{id}' root must have an identity transform.";
			}

			BoxCollider collider = prefab.GetComponent<BoxCollider>();
			if (collider == null)
			{
				yield return $"'{id}' needs a BoxCollider on the root for picking.";
			}
			else
			{
				if (Mathf.Abs(collider.size.x - definition.Width) > Tolerance || Mathf.Abs(collider.size.z - definition.Depth) > Tolerance)
				{
					yield return $"'{id}' collider {collider.size.x:0.##}×{collider.size.z:0.##} differs from footprint {definition.Width}×{definition.Depth}.";
				}
				if (Mathf.Abs(collider.center.x) > Tolerance || Mathf.Abs(collider.center.z) > Tolerance ||
					Mathf.Abs(collider.center.y - collider.size.y / 2f) > Tolerance)
				{
					yield return $"'{id}' collider must stand on the floor at the footprint centre.";
				}
			}

			Transform visual = root.Find(VisualName);
			if (visual == null)
			{
				yield return $"'{id}' needs a '{VisualName}' child.";
				yield break;
			}

			if (!TryGetMeshBounds(root, visual, out Bounds bounds))
			{
				yield return $"'{id}' visual has no meshes.";
			}
			else
			{
				if (bounds.size.x > definition.Width + Tolerance || bounds.size.z > definition.Depth + Tolerance)
				{
					yield return $"'{id}' visual {bounds.size.x:0.##}×{bounds.size.z:0.##} exceeds footprint {definition.Width}×{definition.Depth}.";
				}
				if (Mathf.Abs(bounds.min.y) > Tolerance)
				{
					yield return $"'{id}' visual must rest on the floor (min y {bounds.min.y:0.###}).";
				}
				if (Mathf.Abs(bounds.center.x) > definition.Width / 2f || Mathf.Abs(bounds.center.z) > definition.Depth / 2f)
				{
					yield return $"'{id}' visual is not centred on its footprint.";
				}
			}

			Transform approach = root.Find(ApproachAnchorName);
			bool needsApproach = definition.ApproachSide != FurnitureApproachSide.None;
			if (needsApproach && approach == null)
			{
				yield return $"'{id}' needs an '{ApproachAnchorName}' child.";
			}
			else if (!needsApproach && approach != null)
			{
				yield return $"'{id}' has an '{ApproachAnchorName}' but no approach side.";
			}
			else if (approach != null && Vector3.Distance(approach.localPosition, ApproachPosition(definition.Width, definition.Depth)) > Tolerance)
			{
				yield return $"'{id}' approach anchor {approach.localPosition} must be at {ApproachPosition(definition.Width, definition.Depth)}.";
			}
		}

		// Matches OfficeGrid.ApproachCell at rotation 0: the cell south of the minimum-X column, in root space.
		public static Vector3 ApproachPosition(int width, int depth) => new(-(width - 1) / 2f, 0, -(depth + 1) / 2f);

		public static bool TryGetMeshBounds(Transform root, Transform part, out Bounds bounds)
		{
			bounds = default;
			bool found = false;
			Matrix4x4 toRoot = root.worldToLocalMatrix;
			foreach (MeshFilter filter in part.GetComponentsInChildren<MeshFilter>(true))
			{
				if (filter.sharedMesh == null)
				{
					continue;
				}

				Bounds mesh = filter.sharedMesh.bounds;
				Matrix4x4 matrix = toRoot * filter.transform.localToWorldMatrix;
				for (int corner = 0; corner < 8; corner++)
				{
					Vector3 point = matrix.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents,
						new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
					if (!found)
					{
						bounds = new Bounds(point, Vector3.zero);
						found = true;
					}
					else
					{
						bounds.Encapsulate(point);
					}
				}
			}

			return found;
		}
	}

	[Serializable]
	public sealed class FurnitureViewEntry
	{
		[SerializeField] private string _prefabId;
		[SerializeField] private GameObject _prefab;

		public FurnitureViewEntry(string prefabId, GameObject prefab)
		{
			_prefabId = prefabId;
			_prefab = prefab;
		}

		public string PrefabId => _prefabId;
		public GameObject Prefab => _prefab;
	}
}
