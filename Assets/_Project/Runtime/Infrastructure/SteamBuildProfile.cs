using System;
using System.IO;

namespace RD.Corporation
{
	public enum SteamBuildEdition
	{
		Demo,
		Full
	}

	public readonly struct SteamBuildProfile
	{
		public const int SaveSchemaVersion = 1;
		public const string LegacyV08ProfileFolder = "OfficePreview";

		private readonly SteamBuildEdition _edition;

		private SteamBuildProfile(SteamBuildEdition edition)
		{
			_edition = edition;
		}

		public SteamBuildEdition Edition => _edition;
		public int MaximumEraCount => _edition == SteamBuildEdition.Demo ? 1 : 4;
		public string SaveNamespace => "rd.corporation.steam." + _edition.ToString().ToLowerInvariant();
		public string SettingsPrefix => SaveNamespace + ".";

		public static SteamBuildProfile Demo => new(SteamBuildEdition.Demo);
		public static SteamBuildProfile Full => new(SteamBuildEdition.Full);

		public static SteamBuildProfile Active
		{
			get
			{
#if RD_STEAM_DEMO && RD_STEAM_FULL
				#error A Steam build cannot define both RD_STEAM_DEMO and RD_STEAM_FULL.
#elif RD_STEAM_FULL
				return Full;
#else
				return Demo;
#endif
			}
		}

		public static SteamBuildProfile ForEdition(SteamBuildEdition edition)
		{
			return edition switch
			{
				SteamBuildEdition.Demo => Demo,
				SteamBuildEdition.Full => Full,
				_ => throw new ArgumentOutOfRangeException(nameof(edition), edition, null)
			};
		}

		public string GetSaveDirectory(string persistentDataPath)
		{
			if (string.IsNullOrWhiteSpace(persistentDataPath))
			{
				throw new ArgumentException("A persistent data path is required.", nameof(persistentDataPath));
			}

			return Path.Combine(Path.GetFullPath(persistentDataPath), "Steam", _edition.ToString());
		}
	}
}