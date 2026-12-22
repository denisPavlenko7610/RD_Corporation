using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RD.Corporation
{
	// Per-office scenery around the room and the backdrop colour behind it. Prefabs are authored in grid space:
	// the origin is the outer corner of cell (0, 0), the room covers X 0..width and Z 0..depth, and the scenery stays
	// outside that area so it never touches placement. Gameplay never reads these objects.
	[CreateAssetMenu(menuName = "RD Corporation/Office Surroundings Registry")]
	public sealed class OfficeSurroundingsRegistry : ScriptableObject
	{
		public const string ResourcePath = "OfficeSurroundings";

		[SerializeField] private List<OfficeSurroundingsEntry> _entries = new();

		public IReadOnlyList<OfficeSurroundingsEntry> Entries => _entries;

		public static OfficeSurroundingsRegistry Load() => Resources.Load<OfficeSurroundingsRegistry>(ResourcePath);

		public void SetEntries(IEnumerable<OfficeSurroundingsEntry> entries)
		{
			_entries = entries?.ToList() ?? throw new ArgumentNullException(nameof(entries));
		}

		public OfficeSurroundingsEntry Find(string officeId) => _entries.FirstOrDefault(entry => entry.OfficeId == officeId);

		public IReadOnlyList<string> Validate(ContentRegistry content)
		{
			if (content == null)
			{
				throw new ArgumentNullException(nameof(content));
			}

			List<string> errors = new();
			foreach (OfficeContentDefinition office in content.Offices)
			{
				OfficeSurroundingsEntry entry = Find(office.Id);
				if (entry == null)
				{
					errors.Add($"Office '{office.Id}' has no surroundings.");
				}
				else if (entry.Prefab == null)
				{
					errors.Add($"Office '{office.Id}' surroundings have no prefab.");
				}
				else if (entry.Prefab.GetComponentsInChildren<Collider>(true).Length > 0)
				{
					errors.Add($"Office '{office.Id}' surroundings must not contain colliders.");
				}
				else if (entry.Backdrop.a < 0.99f)
				{
					errors.Add($"Office '{office.Id}' backdrop must be opaque.");
				}
			}

			return errors;
		}
	}

	[Serializable]
	public sealed class OfficeSurroundingsEntry
	{
		[SerializeField] private string _officeId;
		[SerializeField] private GameObject _prefab;
		[SerializeField] private Color _backdrop = Color.white;

		public OfficeSurroundingsEntry(string officeId, GameObject prefab, Color backdrop)
		{
			_officeId = officeId;
			_prefab = prefab;
			_backdrop = backdrop;
		}

		public string OfficeId => _officeId;
		public GameObject Prefab => _prefab;
		public Color Backdrop => _backdrop;
	}
}
