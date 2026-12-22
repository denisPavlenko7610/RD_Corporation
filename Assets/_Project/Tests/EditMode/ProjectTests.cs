using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace RD.Corporation.Tests
{
	public sealed class ProjectTests
	{
		[Test]
		public void ForecastReportsCostTimeAndMissingPeopleWithoutChangingState()
		{
			CompanyBalance balance = new(ContentDefinitionsAsset.LoadRegistry());
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			GameDesignRecipe recipe = balance.Content.GameDesign.CreateDefaultRecipe();
			long cash = state.Finance.Cash;
			int employees = state.Employees.Count;

			ProjectForecast forecast = ProjectForecaster.Estimate(state, recipe, balance);

			Assert.That(forecast.UpfrontCost, Is.EqualTo(600));
			Assert.That(forecast.WorkUnits, Is.EqualTo(56));
			Assert.That(forecast.EstimatedWeeks, Is.GreaterThan(0));
			Assert.That(state.Finance.Cash, Is.EqualTo(cash));
			Assert.That(state.Employees.Count, Is.EqualTo(employees));
			Assert.That(state.Projects, Is.Empty);

			state.Employees.Clear();
			state.Finance.Cash = 0;
			ProjectForecast blocked = ProjectForecaster.Estimate(state, recipe, balance);

			ProjectNeeds expected = ProjectNeeds.Designer | ProjectNeeds.Programmer | ProjectNeeds.Artist |
				ProjectNeeds.Tester | ProjectNeeds.Cash;
			Assert.That(blocked.EstimatedWeeks, Is.Zero);
			Assert.That(blocked.Missing & expected, Is.EqualTo(expected));
		}

		[Test]
		public void ProjectsGetStableIdsIndependentFromOrdersAndRejectBadTitles()
		{
			ContentRegistry content = ContentDefinitionsAsset.LoadRegistry();
			CompanyBalance balance = new(content);
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			GameDesignRecipe recipe = content.GameDesign.CreateDefaultRecipe();
			int orders = state.Orders.Count;

			Assert.That(simulation.ExecuteCommand(new CreateProjectCommand("  ", recipe)).ErrorCode, Is.EqualTo("project.title_invalid"));
			Assert.That(simulation.ExecuteCommand(new CreateProjectCommand(new string('a', 33), recipe)).Succeeded, Is.False);
			Assert.That(state.NextProjectId, Is.EqualTo(1));
			Assert.That(simulation.ExecuteCommand(new CreateProjectCommand(" Signal Yard ", recipe)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new CreateProjectCommand("Second", recipe)).Succeeded, Is.True);

			Assert.That(state.Projects[0].Title, Is.EqualTo("Signal Yard"));
			Assert.That(state.Projects[1].Id, Is.EqualTo(2));
			Assert.That(state.Orders.Count, Is.EqualTo(orders));
		}

		[Test]
		public void ReleaseCreatesOneLinkedProductExactlyOnce()
		{
			ContentRegistry content = ContentDefinitionsAsset.LoadRegistry();
			CompanyBalance balance = new(content);
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			simulation.ExecuteCommand(new CreateProjectCommand("Signal Yard", content.GameDesign.CreateDefaultRecipe()));
			ProjectState project = state.Projects[0];

			Assert.That(simulation.ExecuteCommand(new ReleaseProjectCommand(project.Id)).ErrorCode, Is.EqualTo("project.not_ready"));
			Assert.That(state.Products, Is.Empty);
			project.Stage = ProjectStage.Ready;
			Assert.That(simulation.ExecuteCommand(new ReleaseProjectCommand(project.Id)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new ReleaseProjectCommand(project.Id)).ErrorCode,
				Is.EqualTo("project.already_released"));
			Assert.That(simulation.ExecuteCommand(new CancelProjectCommand(project.Id)).ErrorCode,
				Is.EqualTo("project.cannot_cancel"));

			Assert.That(state.Products, Has.Count.EqualTo(1));
			Assert.That(state.Products[0].ProjectId, Is.EqualTo(project.Id));
			Assert.That(project.ProductId, Is.EqualTo(state.Products[0].Id));
			Assert.That(ProjectRules.IsValid(state), Is.True);
		}

		[Test]
		public void CancelledProjectCannotBeReleased()
		{
			ContentRegistry content = ContentDefinitionsAsset.LoadRegistry();
			CompanyBalance balance = new(content);
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			simulation.ExecuteCommand(new CreateProjectCommand("Signal Yard", content.GameDesign.CreateDefaultRecipe()));

			Assert.That(simulation.ExecuteCommand(new CancelProjectCommand(1)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new ReleaseProjectCommand(1)).ErrorCode, Is.EqualTo("project.not_ready"));
			Assert.That(simulation.ExecuteCommand(new CancelProjectCommand(9)).ErrorCode, Is.EqualTo("project.not_found"));
			Assert.That(state.Products, Is.Empty);
		}

		[Test]
		public void Schema12UpgradeAddsProjectsWithoutResettingWellbeing()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Schema = CompanySimulation.WellbeingSchema;
			state.Employees[0].Motivation = 55;
			state.NextProjectId = 0;
			state.NextProductId = 0;

			CompanySimulation.Upgrade(state, RescueRules.Disabled, null);

			Assert.That(state.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(state.Employees[0].Motivation, Is.EqualTo(55));
			Assert.That(ProjectRules.IsValid(state), Is.True);
		}

		[Test]
		public void Schema13UpgradePreservesProjectsWithoutInventingRecipes()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Schema = CompanySimulation.Schema - 1;
			state.NextProjectId = 2;
			state.Projects.Add(new ProjectState { Id = 1, Title = "Legacy Game", Stage = ProjectStage.Concept });

			CompanySimulation.Upgrade(state, RescueRules.Disabled, null);

			Assert.That(state.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(state.Projects[0].Title, Is.EqualTo("Legacy Game"));
			Assert.That(state.Projects[0].Recipe, Is.Null);
			Assert.That(ProjectRules.IsValid(state), Is.True);
		}

		[Test]
		public void DemoRecipeUsesGameDataDefaultsAndIsCopiedOnlyOnConfirmation()
		{
			ContentRegistry content = ContentDefinitionsAsset.LoadRegistry();
			GameDesignCatalog catalog = content.GameDesign;
			GameDesignRecipe draft = catalog.CreateDefaultRecipe();
			Assert.That(catalog.DemoGenres, Has.Count.EqualTo(4));
			Assert.That(catalog.DemoTopics, Has.Count.EqualTo(8));
			Assert.That(catalog.DemoPlatforms.Select(item => item.Id), Is.EqualTo(new[] { "deskbox" }));
			Assert.That(catalog.DemoProjectSizes.Select(item => item.Id), Is.EqualTo(new[] { "tiny" }));
			Assert.That((draft.GenreId, draft.TopicId, draft.PlatformId, draft.SizeId, draft.AudienceId),
				Is.EqualTo(("puzzle", "space", "deskbox", "tiny", "casual")));
			Assert.That((draft.GameplayPriority, draft.TechnologyPriority, draft.PresentationPriority, draft.Price),
				Is.EqualTo((35, 25, 40, 10)));
			Assert.That(catalog.TryGetUpfrontCost(draft, out long upfrontCost), Is.True);
			Assert.That(upfrontCost, Is.EqualTo(600));

			CompanyBalance balance = new(content);
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			Assert.That(state.Projects, Is.Empty);
			Assert.That(simulation.ExecuteCommand(new CreateProjectCommand("Signal Yard", draft)).Succeeded, Is.True);
			draft.GenreId = "rpg";

			Assert.That(state.Projects[0].Recipe.GenreId, Is.EqualTo("puzzle"));
			Assert.That(ProjectRules.IsValid(state, catalog), Is.True);
		}

		[Test]
		public void InvalidRecipeIsRejectedWithoutChangingProjectState()
		{
			ContentRegistry content = ContentDefinitionsAsset.LoadRegistry();
			CompanyBalance balance = new(content);
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			GameDesignRecipe validRecipe = content.GameDesign.CreateDefaultRecipe();
			GameDesignRecipe[] invalidRecipes =
			{
				WithGenre(validRecipe, "rpg"),
				WithTopic(validRecipe, "sports"),
				WithPlatform(validRecipe, "pocketos"),
				WithSize(validRecipe, "small"),
				WithAudience(validRecipe, "unknown"),
				WithPrice(validRecipe, 4),
				WithPrice(validRecipe, 61),
				WithPriorities(validRecipe, 35, 25, 39)
			};

			foreach (GameDesignRecipe recipe in invalidRecipes)
			{
				Assert.That(simulation.ExecuteCommand(new CreateProjectCommand("Invalid", recipe)).ErrorCode,
					Is.EqualTo("project.recipe_invalid"));
			}

			Assert.That(state.Projects, Is.Empty);
			Assert.That(state.NextProjectId, Is.EqualTo(1));
		}

		[UnityTest]
		public IEnumerator ReleasedProductSurvivesReload()
		{
			Task task = VerifyReload(ContentDefinitionsAsset.LoadRegistry());
			while (!task.IsCompleted)
				yield return null;

			task.GetAwaiter().GetResult();
		}

		private static async Task VerifyReload(ContentRegistry content)
		{
			string directory = Path.Combine(Path.GetTempPath(), "rd-projects-" + Guid.NewGuid().ToString("N"));
			try
			{
				CompanyBalance balance = new(content);
				CompanyState state = CompanySimulation.Create(1000, 42, balance);
				CompanySimulation simulation = new(state, balance.RescueRules, balance);
				simulation.ExecuteCommand(new CreateProjectCommand("Signal Yard", content.GameDesign.CreateDefaultRecipe()));
				state.Projects[0].Stage = ProjectStage.Ready;
				simulation.ExecuteCommand(new ReleaseProjectCommand(1));
				await new CompanySave(directory, content: content).WriteAsync(state, 1);

				CompanyState loaded = (await new CompanySave(directory, content: content).LoadAsync()).State;

				Assert.That(loaded.Products, Has.Count.EqualTo(1));
				Assert.That(loaded.Projects[0].Stage, Is.EqualTo(ProjectStage.Released));
				Assert.That(loaded.Projects[0].Recipe.Price, Is.EqualTo(10));
				Assert.That(loaded.NextProductId, Is.EqualTo(2));
				CompanySimulation loadedSimulation = new(loaded, balance.RescueRules, balance);
				Assert.That(loadedSimulation.ExecuteCommand(new ReleaseProjectCommand(1)).Succeeded, Is.False);
			}
			finally
			{
				if (Directory.Exists(directory))
				{
					Directory.Delete(directory, true);
				}
			}
		}

		private static GameDesignRecipe WithGenre(GameDesignRecipe source, string genreId)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.GenreId = genreId;
			return recipe;
		}

		private static GameDesignRecipe WithTopic(GameDesignRecipe source, string topicId)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.TopicId = topicId;
			return recipe;
		}

		private static GameDesignRecipe WithPlatform(GameDesignRecipe source, string platformId)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.PlatformId = platformId;
			return recipe;
		}

		private static GameDesignRecipe WithSize(GameDesignRecipe source, string sizeId)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.SizeId = sizeId;
			return recipe;
		}

		private static GameDesignRecipe WithAudience(GameDesignRecipe source, string audienceId)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.AudienceId = audienceId;
			return recipe;
		}

		private static GameDesignRecipe WithPrice(GameDesignRecipe source, int price)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.Price = price;
			return recipe;
		}

		private static GameDesignRecipe WithPriorities(GameDesignRecipe source, int gameplay, int technology, int presentation)
		{
			GameDesignRecipe recipe = source.Copy();
			recipe.GameplayPriority = gameplay;
			recipe.TechnologyPriority = technology;
			recipe.PresentationPriority = presentation;
			return recipe;
		}

		[Test]
		public void BrokenProjectProductLinkIsInvalid()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Products.Add(new ProductState { Id = 1, ProjectId = 7, Title = "Ghost" });
			state.NextProductId = 2;

			Assert.That(ProjectRules.IsValid(state), Is.False);
		}
	}
}
