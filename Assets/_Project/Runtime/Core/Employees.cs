using System;
using System.Collections.Generic;

namespace RD.Corporation
{
	public enum EmployeeRole
	{
		Developer,
		Tester,
		Generalist,
		Analyst,
		SupportSpecialist
	}

	public enum EmployeeTrait
	{
		Focus,
		Quality,
		Mentor
	}

	[Serializable]
	public sealed class EmployeeState
	{
		public int Id;
		public int DefinitionId;
		public int DeskId;
		public int OrderId;
		public int Skill;
		public long TrainingEndsAt;
		public bool SupportDuty;
	}

	public sealed class EmployeeDefinition
	{
		public int Id { get; }
		public EmployeeRole Role { get; }
		public EmployeeTrait Trait { get; }
		public int Skill { get; }
		public int Salary { get; }
		public int Fee { get; }

		internal EmployeeDefinition(int id, EmployeeRole role, EmployeeTrait trait, int skill, int salary, int fee)
		{
			Id = id;
			Role = role;
			Trait = trait;
			Skill = skill;
			Salary = salary;
			Fee = fee;
		}
	}

	public static class EmployeeCatalog
	{
		private static readonly EmployeeDefinition[] Definitions =
		{
			new(1, EmployeeRole.Generalist, EmployeeTrait.Mentor, 1, 350, 0),
			new(2, EmployeeRole.Developer, EmployeeTrait.Focus, 1, 350, 0),
			new(3, EmployeeRole.Tester, EmployeeTrait.Quality, 2, 90, 180),
			new(4, EmployeeRole.Generalist, EmployeeTrait.Mentor, 2, 110, 270),
			new(5, EmployeeRole.Developer, EmployeeTrait.Focus, 3, 145, 350),
			new(6, EmployeeRole.Analyst, EmployeeTrait.Mentor, 2, 95, 230),
			new(7, EmployeeRole.SupportSpecialist, EmployeeTrait.Quality, 2, 80, 200)
		};

		public static IReadOnlyList<EmployeeDefinition> Candidates { get; } = Array.AsReadOnly(Definitions);
		public static bool IsKnown(int id) => id > 0 && id <= Definitions.Length;
		public static EmployeeDefinition Get(int id) => Definitions[id - 1];
		public static int SkillOf(EmployeeState worker) => worker.Skill == 0 ? Get(worker.DefinitionId).Skill : worker.Skill;
		public static int TrainingPrice(EmployeeState worker) => 200 + 100 * SkillOf(worker);
		public static bool CanRecruit(EmployeeDefinition definition, CampaignChapter chapter) => definition.Role is not
			(EmployeeRole.Analyst or EmployeeRole.SupportSpecialist) || chapter >= CampaignChapter.ProductStudio;
		public static bool CanSupport(EmployeeRole role) => role is EmployeeRole.Generalist or EmployeeRole.Tester or EmployeeRole.SupportSpecialist;

		internal static int RolePercent(EmployeeRole role, OrderStage stage)
		{
			if (role == EmployeeRole.Generalist)
				return 80;

			return (role == EmployeeRole.Developer && stage == OrderStage.Development) ||
				(role == EmployeeRole.Tester && stage == OrderStage.Verification) ||
				(role == EmployeeRole.Analyst && stage == OrderStage.Research)
					? 100
					: 0;
		}
	}
}