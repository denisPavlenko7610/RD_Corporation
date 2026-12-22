using System;
using System.Collections.Generic;

namespace RD.Corporation
{
	public enum ProjectStage
	{
		Concept,
		Production,
		Qa,
		Ready,
		Released,
		Cancelled
	}

	public enum ProductStatus
	{
		Active,
		Legacy,
		Archived
	}

	[Serializable]
	public sealed class GameDesignRecipe
	{
		public string GenreId;
		public string TopicId;
		public string PlatformId;
		public string SizeId;
		public string AudienceId;
		public int GameplayPriority;
		public int TechnologyPriority;
		public int PresentationPriority;
		public int Price;

		public GameDesignRecipe Copy() => new()
		{
			GenreId = GenreId,
			TopicId = TopicId,
			PlatformId = PlatformId,
			SizeId = SizeId,
			AudienceId = AudienceId,
			GameplayPriority = GameplayPriority,
			TechnologyPriority = TechnologyPriority,
			PresentationPriority = PresentationPriority,
			Price = Price
		};
	}

	public static class ProjectRecipeRules
	{
		public const int MinimumPrice = 5;
		public const int MaximumPrice = 60;

		public static bool IsValid(GameDesignRecipe recipe)
		{
			return recipe != null && !string.IsNullOrWhiteSpace(recipe.GenreId) && !string.IsNullOrWhiteSpace(recipe.TopicId) &&
				!string.IsNullOrWhiteSpace(recipe.PlatformId) && !string.IsNullOrWhiteSpace(recipe.SizeId) &&
				!string.IsNullOrWhiteSpace(recipe.AudienceId) && recipe.GameplayPriority is >= 0 and <= 100 &&
				recipe.TechnologyPriority is >= 0 and <= 100 && recipe.PresentationPriority is >= 0 and <= 100 &&
				(long)recipe.GameplayPriority + recipe.TechnologyPriority + recipe.PresentationPriority == 100 &&
				recipe.Price is >= MinimumPrice and <= MaximumPrice;
		}

		public static bool IsValid(GameDesignRecipe recipe, GameDesignCatalog catalog)
		{
			return catalog != null && IsValid(recipe) &&
				catalog.TryGetGenre(recipe.GenreId, out GenreContentDefinition genre) && genre.Demo &&
				catalog.TryGetTopic(recipe.TopicId, out TopicContentDefinition topic) && topic.Demo &&
				catalog.TryGetPlatform(recipe.PlatformId, out PlatformContentDefinition platform) && platform.Demo &&
				catalog.TryGetProjectSize(recipe.SizeId, out ProjectSizeContentDefinition size) && size.Demo &&
				catalog.TryGetAudience(recipe.AudienceId, out _);
		}
	}

	[Serializable]
	public sealed class ProjectState
	{
		public int Id;
		public string Title;
		public ProjectStage Stage;
		public GameDesignRecipe Recipe;
		// Zero until the project is released.
		public int ProductId;
	}

	[Serializable]
	public sealed class ProductState
	{
		public int Id;
		public int ProjectId;
		public string Title;
		public long ReleasedAt;
		public ProductStatus Status;
	}

	public static class ProjectRules
	{
		public const int MaximumTitleLength = 32;

		public static bool IsValidTitle(string title) =>
			!string.IsNullOrWhiteSpace(title) && title.Length <= MaximumTitleLength && title == title.Trim();

		// Projects and products reference each other one to one, only for released projects.
		public static bool IsValid(CompanyState state, GameDesignCatalog catalog = null)
		{
			if (state.Projects == null || state.Products == null || state.NextProjectId < 1 || state.NextProductId < 1)
			{
				return false;
			}

			Dictionary<int, ProjectState> projects = new();
			int released = 0;
			foreach (ProjectState project in state.Projects)
			{
				if (project == null || project.Id < 1 || project.Id >= state.NextProjectId || !projects.TryAdd(project.Id, project) ||
					!IsValidTitle(project.Title) || !Enum.IsDefined(typeof(ProjectStage), project.Stage) ||
					project.Recipe != null && (!ProjectRecipeRules.IsValid(project.Recipe) ||
						catalog != null && !ProjectRecipeRules.IsValid(project.Recipe, catalog)) ||
					(project.Stage == ProjectStage.Released) != (project.ProductId > 0))
				{
					return false;
				}

				if (project.Stage == ProjectStage.Released)
				{
					released++;
				}
			}

			HashSet<int> products = new();
			foreach (ProductState product in state.Products)
			{
				if (product == null || product.Id < 1 || product.Id >= state.NextProductId || !products.Add(product.Id) ||
					!IsValidTitle(product.Title) || !Enum.IsDefined(typeof(ProductStatus), product.Status) ||
					product.ReleasedAt < 0 || product.ReleasedAt > state.GameSeconds ||
					!projects.TryGetValue(product.ProjectId, out ProjectState project) || project.ProductId != product.Id)
				{
					return false;
				}
			}

			return products.Count == released;
		}
	}
}
