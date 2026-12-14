using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RD.Corporation
{
	public enum EmployeeRole
	{
		Programmer = 0,
		QA = 1,
		Generalist = 2,
		Designer = 3,
		SupportSpecialist = 4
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
		public string Name;
		public string AvatarId;
		public EmployeeRole Role;
		public int Salary;
		public long TrainingEndsAt;
		public bool SupportDuty;
	}

	[Serializable]
	public sealed class EmployeeCandidateState
	{
		public int Id;
		public int DefinitionId;
		public string Name;
		public string AvatarId;
		public EmployeeRole Role;
		public int Skill;
		public int Salary;
		public int Fee;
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
			new(2, EmployeeRole.Programmer, EmployeeTrait.Focus, 1, 350, 0),
			new(3, EmployeeRole.QA, EmployeeTrait.Quality, 2, 90, 180),
			new(4, EmployeeRole.Generalist, EmployeeTrait.Mentor, 2, 110, 270),
			new(5, EmployeeRole.Programmer, EmployeeTrait.Focus, 3, 145, 350),
			new(6, EmployeeRole.Designer, EmployeeTrait.Mentor, 2, 95, 230),
			new(7, EmployeeRole.SupportSpecialist, EmployeeTrait.Quality, 2, 80, 200)
		};
		private static readonly EmployeeDefinition[] MarketDefinitions = Definitions.Where(item => item.Fee > 0).ToArray();

		public static IReadOnlyList<EmployeeDefinition> Candidates { get; } = Array.AsReadOnly(Definitions);
		public static int CandidateMarketSize => MarketDefinitions.Length;
		public static bool IsKnown(int id) => id > 0 && id <= Definitions.Length;
		public static EmployeeDefinition Get(int id) => Definitions[id - 1];
		public static int SkillOf(EmployeeState worker) => worker.Skill == 0 ? Get(worker.DefinitionId).Skill : worker.Skill;
		public static EmployeeRole RoleOf(EmployeeState worker) => worker.Role;
		public static int TrainingPrice(EmployeeState worker) => 200 + 100 * SkillOf(worker);
		public static bool CanRecruit(EmployeeDefinition definition, CampaignChapter chapter) =>
			CanRecruit(definition.Role, chapter);

		public static bool CanRecruit(EmployeeRole role, CampaignChapter chapter) =>
			role != EmployeeRole.SupportSpecialist || chapter >= CampaignChapter.ProductStudio;

		public static bool CanSupport(EmployeeRole role, ContentRegistry content = null) =>
			WorkRatePercent(role, "support", content) > 0;

		internal static void InitializePeople(CompanyState state, CompanyBalance balance)
		{
			HashSet<string> usedNames = new(StringComparer.Ordinal);
			foreach (EmployeeState employee in state.Employees)
				InitializeEmployee(employee, state, balance, usedNames);

			state.Candidates = new List<EmployeeCandidateState>();
			state.NextCandidateId = 1;
			for (int index = 0; index < CandidateMarketSize; index++)
			{
				EmployeeDefinition definition = MarketDefinitions[SeededRandom.NextInt(state, RandomStream.People, MarketDefinitions.Length)];
				state.Candidates.Add(new EmployeeCandidateState
				{
					Id = state.NextCandidateId++,
					DefinitionId = definition.Id,
					Name = GenerateName(state, balance?.Content, usedNames),
					AvatarId = GenerateAvatarId(state),
					Role = definition.Role,
					Skill = definition.Skill,
					Salary = SalaryOf(definition, balance),
					Fee = definition.Fee
				});
			}
		}

		internal static void UpgradePeople(CompanyState state, CompanyBalance balance)
		{
			state.Candidates ??= new List<EmployeeCandidateState>();
			HashSet<string> usedNames = new(state.Employees.Where(item => !string.IsNullOrWhiteSpace(item.Name))
				.Select(item => item.Name), StringComparer.Ordinal);
			foreach (EmployeeState employee in state.Employees)
				InitializeEmployee(employee, state, balance, usedNames);

			if (state.Candidates.Count == 0)
			{
				InitializeCandidateMarket(state, balance, usedNames);
				return;
			}

			int highestId = state.Candidates.Max(item => item.Id);
			state.NextCandidateId = Math.Max(state.NextCandidateId, checked(highestId + 1));
		}

		private static void InitializeCandidateMarket(CompanyState state, CompanyBalance balance, HashSet<string> usedNames)
		{
			state.NextCandidateId = Math.Max(1, state.NextCandidateId);
			for (int index = 0; index < CandidateMarketSize; index++)
			{
				EmployeeDefinition definition = MarketDefinitions[SeededRandom.NextInt(state, RandomStream.People, MarketDefinitions.Length)];
				state.Candidates.Add(new EmployeeCandidateState
				{
					Id = state.NextCandidateId++,
					DefinitionId = definition.Id,
					Name = GenerateName(state, balance?.Content, usedNames),
					AvatarId = GenerateAvatarId(state),
					Role = definition.Role,
					Skill = definition.Skill,
					Salary = SalaryOf(definition, balance),
					Fee = definition.Fee
				});
			}
		}

		private static void InitializeEmployee(
			EmployeeState employee,
			CompanyState state,
			CompanyBalance balance,
			HashSet<string> usedNames
		)
		{
			EmployeeDefinition definition = Get(employee.DefinitionId);
			if (string.IsNullOrWhiteSpace(employee.Name))
				employee.Name = GenerateName(state, balance?.Content, usedNames);
			else
				usedNames.Add(employee.Name);
			if (string.IsNullOrWhiteSpace(employee.AvatarId))
				employee.AvatarId = GenerateAvatarId(state);
			if (employee.Skill == 0)
				employee.Skill = definition.Skill;
			if (employee.Salary == 0)
				employee.Salary = SalaryOf(definition, balance);
			employee.Role = definition.Role;
		}

		private static int SalaryOf(EmployeeDefinition definition, CompanyBalance balance) =>
			balance != null && definition.Id <= 2 ? balance.StartingEmployeeSalary : definition.Salary;

		private static string GenerateName(CompanyState state, ContentRegistry content, HashSet<string> usedNames)
		{
			EmployeeNameContentDefinition[] givenNames = content?.EmployeeNames.Where(item => item.NameKind == "given").ToArray()
				?? Array.Empty<EmployeeNameContentDefinition>();
			EmployeeNameContentDefinition[] familyNames = content?.EmployeeNames.Where(item => item.NameKind == "family").ToArray()
				?? Array.Empty<EmployeeNameContentDefinition>();
			if (givenNames.Length == 0 || familyNames.Length == 0)
			{
				string fallback = "Employee " + (usedNames.Count + 1).ToString("D2", CultureInfo.InvariantCulture);
				usedNames.Add(fallback);
				return fallback;
			}

			string name = string.Empty;
			for (int attempt = 0; attempt < 16; attempt++)
			{
				string given = givenNames[SeededRandom.NextInt(state, RandomStream.People, givenNames.Length)].Name;
				string family = familyNames[SeededRandom.NextInt(state, RandomStream.People, familyNames.Length)].Name;
				name = given + " " + family;
				if (usedNames.Add(name))
					return name;
			}

			int suffix = 2;
			string uniqueName = name + " " + suffix.ToString(CultureInfo.InvariantCulture);
			while (!usedNames.Add(uniqueName))
				uniqueName = name + " " + (++suffix).ToString(CultureInfo.InvariantCulture);
			return uniqueName;
		}

		private static string GenerateAvatarId(CompanyState state) =>
			"avatar_" + (SeededRandom.NextInt(state, RandomStream.People, 6) + 1).ToString(CultureInfo.InvariantCulture);

		internal static int RolePercent(EmployeeRole role, OrderStage stage, ContentRegistry content = null)
		{
			string workPackageId = stage switch
			{
				OrderStage.Research => "research",
				OrderStage.Development => "programming",
				OrderStage.Verification => "qa",
				_ => null
			};
			return workPackageId == null ? 0 : WorkRatePercent(role, workPackageId, content);
		}

		internal static int WorkRatePercent(EmployeeRole role, string workPackageId, ContentRegistry content = null)
		{
			string roleId = RoleId(role);
			if (content != null && roleId != null && content.TryGetRole(roleId, out RoleContentDefinition definition))
				return definition.WorkRateBasisPoints(workPackageId) / 100;

			return workPackageId switch
			{
				"design" => role switch
				{
					EmployeeRole.Generalist => 80,
					EmployeeRole.Designer => 100,
					_ => 0
				},
				"research" => role switch
				{
					EmployeeRole.Generalist => 80,
					EmployeeRole.Designer => 100,
					_ => 0
				},
				"programming" => role switch
				{
					EmployeeRole.Generalist => 80,
					EmployeeRole.Programmer => 100,
					_ => 0
				},
				"qa" => role switch
				{
					EmployeeRole.Generalist => 80,
					EmployeeRole.QA => 100,
					_ => 0
				},
				"support" => role switch
				{
					EmployeeRole.Generalist or EmployeeRole.QA => 75,
					EmployeeRole.SupportSpecialist => 100,
					_ => 0
				},
				_ => 0
			};
		}

		private static string RoleId(EmployeeRole role) => role switch
		{
			EmployeeRole.Generalist => "generalist",
			EmployeeRole.Programmer => "programmer",
			EmployeeRole.Designer => "designer",
			EmployeeRole.QA => "qa",
			EmployeeRole.SupportSpecialist => "support",
			_ => null
		};
	}
}