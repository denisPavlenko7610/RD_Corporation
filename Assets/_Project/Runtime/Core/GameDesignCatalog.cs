using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace RD.Corporation
{
	public sealed class GenreContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }
		public int DemandBasisPoints { get; }
		public int GameplayPriority { get; }
		public int TechnologyPriority { get; }
		public int PresentationPriority { get; }

		public GenreContentDefinition(string id, string nameKey, string minimumEraId, bool demo, int demandBasisPoints,
			int gameplayPriority, int technologyPriority, int presentationPriority)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			DemandBasisPoints = demandBasisPoints;
			GameplayPriority = gameplayPriority;
			TechnologyPriority = technologyPriority;
			PresentationPriority = presentationPriority;
		}
	}

	public sealed class TopicContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }

		public TopicContentDefinition(string id, string nameKey, string minimumEraId, bool demo)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
		}
	}

	public sealed class AudienceContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public int DemandBasisPoints { get; }
		public int QualitySensitivityBasisPoints { get; }
		public int PriceSensitivityBasisPoints { get; }
		public int OriginalitySensitivityBasisPoints { get; }
		public int TrustSensitivityBasisPoints { get; }

		public AudienceContentDefinition(string id, string nameKey, int demandBasisPoints, int qualitySensitivityBasisPoints,
			int priceSensitivityBasisPoints, int originalitySensitivityBasisPoints, int trustSensitivityBasisPoints)
		{
			Id = id;
			NameKey = nameKey;
			DemandBasisPoints = demandBasisPoints;
			QualitySensitivityBasisPoints = qualitySensitivityBasisPoints;
			PriceSensitivityBasisPoints = priceSensitivityBasisPoints;
			OriginalitySensitivityBasisPoints = originalitySensitivityBasisPoints;
			TrustSensitivityBasisPoints = trustSensitivityBasisPoints;
		}
	}

	public sealed class PlatformContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }
		public int WeeklyDemand { get; }
		public int CommissionBasisPoints { get; }
		public int LicenseCost { get; }
		public int CoreFitBasisPoints { get; }
		public int CasualFitBasisPoints { get; }
		public int FamilyFitBasisPoints { get; }
		public int MinimumUnlockedCompatibleModules { get; }
		public int SupportWeeks { get; }
		public string RequiredTechId { get; }

		public PlatformContentDefinition(string id, string nameKey, string minimumEraId, bool demo, int weeklyDemand,
			int commissionBasisPoints, int licenseCost, int coreFitBasisPoints, int casualFitBasisPoints, int familyFitBasisPoints,
			int minimumUnlockedCompatibleModules, int supportWeeks, string requiredTechId)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			WeeklyDemand = weeklyDemand;
			CommissionBasisPoints = commissionBasisPoints;
			LicenseCost = licenseCost;
			CoreFitBasisPoints = coreFitBasisPoints;
			CasualFitBasisPoints = casualFitBasisPoints;
			FamilyFitBasisPoints = familyFitBasisPoints;
			MinimumUnlockedCompatibleModules = minimumUnlockedCompatibleModules;
			SupportWeeks = supportWeeks;
			RequiredTechId = requiredTechId;
		}
	}

	public sealed class ProjectSizeContentDefinition
	{
		public string Id { get; }
		public string NameKey { get; }
		public string MinimumEraId { get; }
		public bool Demo { get; }
		public int DesignWorkUnits { get; }
		public int ProductionWorkUnits { get; }
		public int QaWorkUnits { get; }
		public int UpfrontCost { get; }
		public int DefaultPrice { get; }
		public int MinimumTeam { get; }
		public int RecommendedMaximumTeam { get; }
		public int LifetimeWeeks { get; }
		public int ProgrammingShareBasisPoints { get; }

		public ProjectSizeContentDefinition(string id, string nameKey, string minimumEraId, bool demo, int designWorkUnits,
			int productionWorkUnits, int qaWorkUnits, int upfrontCost, int defaultPrice, int minimumTeam,
			int recommendedMaximumTeam, int lifetimeWeeks, int programmingShareBasisPoints)
		{
			Id = id;
			NameKey = nameKey;
			MinimumEraId = minimumEraId;
			Demo = demo;
			DesignWorkUnits = designWorkUnits;
			ProductionWorkUnits = productionWorkUnits;
			QaWorkUnits = qaWorkUnits;
			UpfrontCost = upfrontCost;
			DefaultPrice = defaultPrice;
			MinimumTeam = minimumTeam;
			RecommendedMaximumTeam = recommendedMaximumTeam;
			LifetimeWeeks = lifetimeWeeks;
			ProgrammingShareBasisPoints = programmingShareBasisPoints;
		}
	}

	public sealed class GameDesignCatalog
	{
		private readonly IReadOnlyDictionary<string, GenreContentDefinition> _genresById;
		private readonly IReadOnlyDictionary<string, TopicContentDefinition> _topicsById;
		private readonly IReadOnlyDictionary<string, AudienceContentDefinition> _audiencesById;
		private readonly IReadOnlyDictionary<string, PlatformContentDefinition> _platformsById;
		private readonly IReadOnlyDictionary<string, ProjectSizeContentDefinition> _projectSizesById;

		public IReadOnlyList<GenreContentDefinition> Genres { get; }
		public IReadOnlyList<GenreContentDefinition> DemoGenres { get; }
		public IReadOnlyList<TopicContentDefinition> Topics { get; }
		public IReadOnlyList<TopicContentDefinition> DemoTopics { get; }
		public IReadOnlyList<AudienceContentDefinition> Audiences { get; }
		public IReadOnlyList<PlatformContentDefinition> Platforms { get; }
		public IReadOnlyList<PlatformContentDefinition> DemoPlatforms { get; }
		public IReadOnlyList<ProjectSizeContentDefinition> ProjectSizes { get; }
		public IReadOnlyList<ProjectSizeContentDefinition> DemoProjectSizes { get; }

		public GameDesignCatalog(IEnumerable<GenreContentDefinition> genres, IEnumerable<TopicContentDefinition> topics,
			IEnumerable<AudienceContentDefinition> audiences, IEnumerable<PlatformContentDefinition> platforms,
			IEnumerable<ProjectSizeContentDefinition> projectSizes)
		{
			Genres = CopyWithUniqueIds(genres, "genres", item => item.Id);
			Topics = CopyWithUniqueIds(topics, "topics", item => item.Id);
			Audiences = CopyWithUniqueIds(audiences, "audiences", item => item.Id);
			Platforms = CopyWithUniqueIds(platforms, "platforms", item => item.Id);
			ProjectSizes = CopyWithUniqueIds(projectSizes, "project_sizes", item => item.Id);
			DemoGenres = Array.AsReadOnly(Genres.Where(item => item.Demo).ToArray());
			DemoTopics = Array.AsReadOnly(Topics.Where(item => item.Demo).ToArray());
			DemoPlatforms = Array.AsReadOnly(Platforms.Where(item => item.Demo).ToArray());
			DemoProjectSizes = Array.AsReadOnly(ProjectSizes.Where(item => item.Demo).ToArray());

			if (Genres.Count == 0 || Topics.Count == 0 || Audiences.Count == 0 || Platforms.Count == 0 || ProjectSizes.Count == 0 ||
				Genres.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || string.IsNullOrWhiteSpace(item.MinimumEraId) ||
					item.DemandBasisPoints < 0 || item.GameplayPriority is < 0 or > 100 ||
					item.TechnologyPriority is < 0 or > 100 || item.PresentationPriority is < 0 or > 100 ||
					item.GameplayPriority + item.TechnologyPriority + item.PresentationPriority != 100) ||
				Topics.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || string.IsNullOrWhiteSpace(item.MinimumEraId)) ||
				Audiences.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || item.DemandBasisPoints < 0 ||
					item.QualitySensitivityBasisPoints < 0 || item.PriceSensitivityBasisPoints < 0 ||
					item.OriginalitySensitivityBasisPoints < 0 || item.TrustSensitivityBasisPoints < 0) ||
				Platforms.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || string.IsNullOrWhiteSpace(item.MinimumEraId) ||
					item.WeeklyDemand < 0 || item.CommissionBasisPoints is < 0 or > 10000 || item.LicenseCost < 0 ||
					item.CoreFitBasisPoints < 0 || item.CasualFitBasisPoints < 0 || item.FamilyFitBasisPoints < 0 ||
					item.MinimumUnlockedCompatibleModules < 0 || item.SupportWeeks <= 0 || string.IsNullOrWhiteSpace(item.RequiredTechId)) ||
				ProjectSizes.Any(item => string.IsNullOrWhiteSpace(item.NameKey) || string.IsNullOrWhiteSpace(item.MinimumEraId) ||
					item.DesignWorkUnits <= 0 || item.ProductionWorkUnits <= 0 || item.QaWorkUnits <= 0 || item.UpfrontCost < 0 ||
					item.DefaultPrice is < ProjectRecipeRules.MinimumPrice or > ProjectRecipeRules.MaximumPrice ||
					item.MinimumTeam <= 0 || item.RecommendedMaximumTeam < item.MinimumTeam || item.LifetimeWeeks <= 0 ||
					item.ProgrammingShareBasisPoints is < 0 or > 10000))
			{
				throw new ContentValidationException("The game design tables contain invalid metadata, ranges, priorities or costs.");
			}

			if (DemoGenres.Count != 4 || DemoTopics.Count != 8 || DemoPlatforms.Count != 1 ||
				DemoPlatforms[0].Id != "deskbox" || DemoProjectSizes.Count != 1 || DemoProjectSizes[0].Id != "tiny" ||
				Audiences.Count != 3 || !Audiences.Select(item => item.Id).ToHashSet(StringComparer.Ordinal)
					.SetEquals(new[] { "casual", "core", "family" }))
			{
				throw new ContentValidationException("The demo game design catalog must contain 4 genres, 8 topics, DeskBox PC, Tiny size and 3 audiences.");
			}

			_genresById = new ReadOnlyDictionary<string, GenreContentDefinition>(Genres.ToDictionary(item => item.Id, StringComparer.Ordinal));
			_topicsById = new ReadOnlyDictionary<string, TopicContentDefinition>(Topics.ToDictionary(item => item.Id, StringComparer.Ordinal));
			_audiencesById = new ReadOnlyDictionary<string, AudienceContentDefinition>(Audiences.ToDictionary(item => item.Id, StringComparer.Ordinal));
			_platformsById = new ReadOnlyDictionary<string, PlatformContentDefinition>(Platforms.ToDictionary(item => item.Id, StringComparer.Ordinal));
			_projectSizesById = new ReadOnlyDictionary<string, ProjectSizeContentDefinition>(ProjectSizes.ToDictionary(item => item.Id, StringComparer.Ordinal));
		}

		public GameDesignRecipe CreateDefaultRecipe()
		{
			GenreContentDefinition genre = DemoGenres[0];
			return new GameDesignRecipe
			{
				GenreId = genre.Id,
				TopicId = DemoTopics[0].Id,
				PlatformId = DemoPlatforms[0].Id,
				SizeId = DemoProjectSizes[0].Id,
				AudienceId = Audiences[0].Id,
				GameplayPriority = genre.GameplayPriority,
				TechnologyPriority = genre.TechnologyPriority,
				PresentationPriority = genre.PresentationPriority,
				Price = DemoProjectSizes[0].DefaultPrice
			};
		}

		public bool TryGetGenre(string id, out GenreContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _genresById.TryGetValue(id, out definition);
		}
		public bool TryGetTopic(string id, out TopicContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _topicsById.TryGetValue(id, out definition);
		}
		public bool TryGetAudience(string id, out AudienceContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _audiencesById.TryGetValue(id, out definition);
		}
		public bool TryGetPlatform(string id, out PlatformContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _platformsById.TryGetValue(id, out definition);
		}
		public bool TryGetProjectSize(string id, out ProjectSizeContentDefinition definition)
		{
			definition = null;
			return !string.IsNullOrWhiteSpace(id) && _projectSizesById.TryGetValue(id, out definition);
		}

		public bool TryGetUpfrontCost(GameDesignRecipe recipe, out long cost)
		{
			cost = 0;
			if (!ProjectRecipeRules.IsValid(recipe, this))
			{
				return false;
			}

			cost = checked((long)_projectSizesById[recipe.SizeId].UpfrontCost + _platformsById[recipe.PlatformId].LicenseCost);
			return true;
		}

		private static IReadOnlyList<T> CopyWithUniqueIds<T>(IEnumerable<T> source, string table, Func<T, string> getId)
			where T : class
		{
			if (source == null)
			{
				throw new ContentValidationException($"The '{table}' content table is missing.");
			}

			List<T> copy = source.ToList();
			HashSet<string> ids = new(StringComparer.Ordinal);
			for (int index = 0; index < copy.Count; index++)
			{
				T item = copy[index];
				if (item == null || string.IsNullOrWhiteSpace(getId(item)))
				{
					throw new ContentValidationException($"The '{table}' table contains a missing record ID at row {index + 2}.");
				}
				if (!ids.Add(getId(item)))
				{
					throw new ContentValidationException($"The '{table}' table contains duplicate ID '{getId(item)}'.");
				}
			}

			return Array.AsReadOnly(copy.ToArray());
		}
	}
}