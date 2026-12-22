using System;

namespace RD.Corporation
{
	/// <summary>
	/// Cost and duration of a new game if the current team worked on it alone. Reads the state and never changes it;
	/// equipment, traits and fatigue are not included.
	/// </summary>
	public static class ProjectForecaster
	{
		public static ProjectForecast Estimate(CompanyState state, GameDesignRecipe recipe, CompanyBalance balance)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (balance == null)
			{
				throw new ArgumentNullException(nameof(balance));
			}

			GameDesignCatalog catalog = balance.Content.GameDesign;
			if (catalog == null || recipe == null || !catalog.TryGetProjectSize(recipe.SizeId, out ProjectSizeContentDefinition size) ||
				!catalog.TryGetPlatform(recipe.PlatformId, out PlatformContentDefinition platform))
			{
				return null;
			}

			int programming = (int)((long)size.ProductionWorkUnits * size.ProgrammingShareBasisPoints / 10000);
			ProjectNeeds missing = ProjectNeeds.None;
			double weeks = 0;
			Add("design", size.DesignWorkUnits, ProjectNeeds.Designer);
			Add("programming", programming, ProjectNeeds.Programmer);
			Add("art", size.ProductionWorkUnits - programming, ProjectNeeds.Artist);
			Add("qa", size.QaWorkUnits, ProjectNeeds.Tester);
			bool staffed = missing == ProjectNeeds.None;

			int cost = checked(size.UpfrontCost + platform.LicenseCost);
			if (!state.HasQaStand)
			{
				missing |= ProjectNeeds.QaStand;
			}
			if (state.Finance.Cash < cost)
			{
				missing |= ProjectNeeds.Cash;
			}

			return new ProjectForecast(cost, size.DesignWorkUnits + size.ProductionWorkUnits + size.QaWorkUnits,
				staffed ? (int)Math.Ceiling(weeks - 1e-9) : 0, missing);

			void Add(string workPackageId, int units, ProjectNeeds need)
			{
				if (units == 0)
				{
					return;
				}

				double weekly = 0;
				foreach (EmployeeState worker in state.Employees)
				{
					if (worker.DeskId != 0 && worker.TrainingEndsAt == 0)
					{
						weekly += balance.BaseWorkPerWeek * (75 + 25 * EmployeeCatalog.SkillOf(worker)) / 100d *
							EmployeeCatalog.WorkRatePercent(EmployeeCatalog.RoleOf(worker), workPackageId, balance.Content) / 100d;
					}
				}

				if (weekly <= 0)
				{
					missing |= need;
				}
				else
				{
					weeks += units / weekly;
				}
			}
		}
	}
}
