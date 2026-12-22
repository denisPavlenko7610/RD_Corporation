namespace RD.Corporation
{
	public sealed class CreateProjectCommand : CompanyCommand
	{
		private readonly GameDesignRecipe _recipe;

		public CreateProjectCommand(string title, GameDesignRecipe recipe)
		{
			Title = title;
			_recipe = recipe?.Copy();
		}

		public string Title { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			string title = Title?.Trim();
			if (!ProjectRules.IsValidTitle(title))
			{
				return CommandResult.Rejected("project.title_invalid");
			}
			if (simulation.Content?.GameDesign == null)
			{
				return CommandResult.Rejected("project.recipe_catalog_unavailable");
			}
			if (!ProjectRecipeRules.IsValid(_recipe, simulation.Content.GameDesign))
			{
				return CommandResult.Rejected("project.recipe_invalid");
			}

			state.Projects.Add(new ProjectState
			{
				Id = state.NextProjectId++,
				Title = title,
				Stage = ProjectStage.Concept,
				Recipe = _recipe.Copy()
			});
			return CommandResult.Success();
		}
	}

	public sealed class CancelProjectCommand : CompanyCommand
	{
		public CancelProjectCommand(int projectId) => ProjectId = projectId;
		public int ProjectId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			ProjectState project = state.Projects.Find(item => item.Id == ProjectId);
			if (project == null)
			{
				return CommandResult.Rejected("project.not_found", ProjectId);
			}

			if (project.Stage is ProjectStage.Released or ProjectStage.Cancelled)
			{
				return CommandResult.Rejected("project.cannot_cancel", ProjectId);
			}

			project.Stage = ProjectStage.Cancelled;
			return CommandResult.Success();
		}
	}

	public sealed class ReleaseProjectCommand : CompanyCommand
	{
		public ReleaseProjectCommand(int projectId) => ProjectId = projectId;
		public int ProjectId { get; }

		internal override CommandResult Execute(CompanySimulation simulation, CompanyState state)
		{
			ProjectState project = state.Projects.Find(item => item.Id == ProjectId);
			if (project == null)
			{
				return CommandResult.Rejected("project.not_found", ProjectId);
			}

			if (project.Stage == ProjectStage.Released)
			{
				return CommandResult.Rejected("project.already_released", ProjectId);
			}

			if (project.Stage != ProjectStage.Ready)
			{
				return CommandResult.Rejected("project.not_ready", ProjectId);
			}

			ProductState product = new()
			{
				Id = state.NextProductId++,
				ProjectId = project.Id,
				Title = project.Title,
				ReleasedAt = state.GameSeconds,
				Status = ProductStatus.Active
			};
			state.Products.Add(product);
			project.ProductId = product.Id;
			project.Stage = ProjectStage.Released;
			return CommandResult.Success();
		}
	}
}
