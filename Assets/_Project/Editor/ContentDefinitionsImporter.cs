using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using RD.Corporation;
using UnityEditor;
using UnityEngine;

namespace RD.Corporation.Editor
{
	public static class ContentDefinitionsImporter
	{
		private const string AssetPath = "Assets/_Project/Settings/Resources/ContentDefinitions.asset";

		private static readonly string[] OfficeColumns =
		{
			"id", "name_key", "min_era_id", "demo", "width", "depth", "move_cost", "monthly_cost", "capacity",
			"min_reputation", "power_capacity", "entrance_x", "entrance_z", "reserved_entrance_rotation"
		};

		private static readonly string[] FurnitureColumns =
		{
			"id", "name_key", "min_era_id", "demo", "cost", "width", "depth", "desk_slots", "qa_slots",
			"compute_capacity", "charge_slots", "power_draw", "equipment_rate_bp", "training_slots", "support_slots",
			"prefab_id", "approach_side", "blocks_walk", "category"
		};

		private static readonly string[] FurnitureEffectColumns =
		{
			"furniture_id", "effect_type", "target", "radius_cells", "amount_bp"
		};

		private static readonly string[] StartingFurnitureColumns =
		{
			"instance_id", "furniture_id", "x", "z", "rotation", "paid_cost"
		};

		private static readonly string[] StartingEmployeeColumns =
		{
			"instance_id", "role_id", "desk_instance_id", "skill_level", "salary", "motivation", "fatigue", "trait_id"
		};

		private static readonly string[] WorkPackageColumns =
		{
			"id", "name_key", "required_resource", "human_required"
		};

		private static readonly string[] BalanceColumns =
		{
			"id", "value", "unit", "source"
		};

		private static readonly string[] EmployeeNameColumns =
		{
			"id", "name", "name_kind"
		};

		private static readonly string[] RoleColumns =
		{
			"id", "name_key", "min_era_id", "demo", "base_salary", "hire_cost", "design_bp", "programming_bp",
			"art_bp", "qa_bp", "support_bp", "marketing_bp", "build_bp", "research_bp"
		};

		[MenuItem("Tools/RD Corporation/Import Content Definitions from GameData")]
		public static void ImportGameData()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string dataDirectory = Path.Combine(projectRoot, "GameData");
			ContentRegistry registry = ImportFromDirectory(dataDirectory, AssetPath);
			Debug.Log($"Imported content definitions: {registry.Offices.Count} offices, {registry.Furniture.Count} furniture items, " +
				$"{registry.FurnitureEffects.Count} effects, {registry.Balance.Count} balance values, {registry.EmployeeNames.Count} employee names " +
				$"and {registry.Roles.Count} roles.");
		}

		[MenuItem("Tools/RD Corporation/Validate Content Definitions")]
		public static void ValidateAsset()
		{
			ContentDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<ContentDefinitionsAsset>(AssetPath);
			if (asset == null)
				throw new ContentValidationException($"Content definitions asset '{AssetPath}' is missing.");

			ContentRegistry registry = asset.Validate();
			Debug.Log($"Content definitions are valid: {registry.Offices.Count} offices, {registry.Furniture.Count} furniture items, " +
				$"{registry.FurnitureEffects.Count} effects, {registry.Balance.Count} balance values.", asset);
		}

		public static ContentRegistry ImportFromDirectory(string dataDirectory, string assetPath)
		{
			if (string.IsNullOrWhiteSpace(dataDirectory))
				throw new ArgumentException("A GameData directory is required.", nameof(dataDirectory));
			if (string.IsNullOrWhiteSpace(assetPath))
				throw new ArgumentException("An asset path is required.", nameof(assetPath));

			OfficeContentData[] offices = ParseOffices(ReadFile(dataDirectory, "offices.csv"));
			FurnitureContentData[] furniture = ParseFurnitureCsv(ReadFile(dataDirectory, "furniture.csv"),
				Path.Combine(dataDirectory, "furniture.csv"));
			FurnitureEffectContentData[] effects = ParseFurnitureEffects(ReadFile(dataDirectory, "furniture_effects.csv"));
			StartingFurnitureContentData[] startingFurniture = ParseStartingFurniture(ReadFile(dataDirectory, "starting_furniture.csv"));
			StartingEmployeeContentData[] startingEmployees = ParseStartingEmployees(ReadFile(dataDirectory, "starting_employees.csv"));
			WorkPackageContentData[] workPackages = ParseWorkPackages(ReadFile(dataDirectory, "work_packages.csv"));
			BalanceContentData[] balance = ParseBalance(ReadFile(dataDirectory, "balance.csv"));
			EmployeeNameContentData[] employeeNames = ParseEmployeeNames(ReadFile(dataDirectory, "employee_names.csv"));
			RoleContentData[] roles = ParseRoles(ReadFile(dataDirectory, "roles.csv"));

			ContentRegistry importedRegistry = CreateRegistry(offices, furniture, effects, startingFurniture, startingEmployees,
				workPackages, balance, employeeNames, roles);
			EnsureAssetFolder(assetPath);
			ContentDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<ContentDefinitionsAsset>(assetPath);
			if (asset == null)
			{
				string projectRoot = Directory.GetParent(Application.dataPath).FullName;
				string absoluteAssetPath = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
				if (File.Exists(absoluteAssetPath))
					throw new InvalidOperationException($"An asset already exists at '{assetPath}' but is not a content definitions asset.");

				asset = ScriptableObject.CreateInstance<ContentDefinitionsAsset>();
				AssetDatabase.CreateAsset(asset, assetPath);
			}

			asset.ReplaceContents(offices, furniture, effects, startingFurniture, startingEmployees, workPackages, balance, employeeNames,
				roles);
			asset.Validate();
			EditorUtility.SetDirty(asset);
			AssetDatabase.SaveAssets();
			AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
			return importedRegistry;
		}

		public static FurnitureContentData[] ParseFurnitureCsv(string csv, string sourceName = "furniture.csv")
		{
			CsvTable table = ReadTable(csv, sourceName, FurnitureColumns);
			FurnitureContentData[] rows = table.Rows.Select(row => new FurnitureContentData
			{
				Id = RequiredString(table, row, "id"),
				NameKey = RequiredString(table, row, "name_key"),
				MinimumEraId = RequiredString(table, row, "min_era_id"),
				Demo = Boolean01(table, row, "demo"),
				Category = Category(table, row, "category"),
				Cost = Integer(table, row, "cost"),
				Width = Integer(table, row, "width"),
				Depth = Integer(table, row, "depth"),
				DeskSlots = Integer(table, row, "desk_slots"),
				QaSlots = Integer(table, row, "qa_slots"),
				ComputeCapacity = Integer(table, row, "compute_capacity"),
				ChargeSlots = Integer(table, row, "charge_slots"),
				PowerDraw = Integer(table, row, "power_draw"),
				EquipmentRateBasisPoints = Integer(table, row, "equipment_rate_bp"),
				TrainingSlots = Integer(table, row, "training_slots"),
				SupportSlots = Integer(table, row, "support_slots"),
				PrefabId = RequiredString(table, row, "prefab_id"),
				ApproachSide = ApproachSide(table, row, "approach_side"),
				BlocksWalk = Boolean01(table, row, "blocks_walk")
			}).ToArray();

			EnsureUnique(rows, sourceName, item => item.Id, table.Rows);
			return rows;
		}

		private static OfficeContentData[] ParseOffices(string csv)
		{
			CsvTable table = ReadTable(csv, "offices.csv", OfficeColumns);
			OfficeContentData[] rows = table.Rows.Select(row => new OfficeContentData
			{
				Id = RequiredString(table, row, "id"),
				NameKey = RequiredString(table, row, "name_key"),
				MinimumEraId = RequiredString(table, row, "min_era_id"),
				Demo = Boolean01(table, row, "demo"),
				Width = Integer(table, row, "width"),
				Depth = Integer(table, row, "depth"),
				MoveCost = Integer(table, row, "move_cost"),
				MonthlyCost = Integer(table, row, "monthly_cost"),
				Capacity = Integer(table, row, "capacity"),
				MinimumReputation = Integer(table, row, "min_reputation"),
				PowerCapacity = Integer(table, row, "power_capacity"),
				EntranceX = Integer(table, row, "entrance_x"),
				EntranceZ = Integer(table, row, "entrance_z"),
				ReservedEntranceRotation = Integer(table, row, "reserved_entrance_rotation")
			}).ToArray();

			EnsureUnique(rows, "offices.csv", item => item.Id, table.Rows);
			return rows;
		}

		private static FurnitureEffectContentData[] ParseFurnitureEffects(string csv)
		{
			CsvTable table = ReadTable(csv, "furniture_effects.csv", FurnitureEffectColumns);
			FurnitureEffectContentData[] rows = table.Rows.Select(row =>
			{
				return new FurnitureEffectContentData
				{
					FurnitureId = RequiredString(table, row, "furniture_id"),
					Kind = EffectKind(table, row, "effect_type"),
					TargetId = RequiredString(table, row, "target"),
					RadiusCells = Integer(table, row, "radius_cells"),
					AmountBasisPoints = Integer(table, row, "amount_bp")
				};
			}).ToArray();

			EnsureUnique(rows, "furniture_effects.csv", item => item.ToDefinition().Id, table.Rows);
			return rows;
		}

		private static StartingFurnitureContentData[] ParseStartingFurniture(string csv)
		{
			CsvTable table = ReadTable(csv, "starting_furniture.csv", StartingFurnitureColumns);
			StartingFurnitureContentData[] rows = table.Rows.Select(row => new StartingFurnitureContentData
			{
				InstanceId = PositiveInteger(table, row, "instance_id"),
				FurnitureId = RequiredString(table, row, "furniture_id"),
				X = Integer(table, row, "x"),
				Z = Integer(table, row, "z"),
				Rotation = Integer(table, row, "rotation"),
				PaidCost = Integer(table, row, "paid_cost")
			}).ToArray();

			EnsureUnique(rows, "starting_furniture.csv", item => item.InstanceId.ToString(CultureInfo.InvariantCulture), table.Rows);
			return rows;
		}

		private static StartingEmployeeContentData[] ParseStartingEmployees(string csv)
		{
			CsvTable table = ReadTable(csv, "starting_employees.csv", StartingEmployeeColumns);
			StartingEmployeeContentData[] rows = table.Rows.Select(row => new StartingEmployeeContentData
			{
				InstanceId = PositiveInteger(table, row, "instance_id"),
				RoleId = RequiredString(table, row, "role_id"),
				DeskInstanceId = Integer(table, row, "desk_instance_id"),
				SkillLevel = Integer(table, row, "skill_level"),
				Salary = Integer(table, row, "salary"),
				Motivation = Integer(table, row, "motivation"),
				Fatigue = Integer(table, row, "fatigue"),
				TraitId = RequiredString(table, row, "trait_id")
			}).ToArray();

			EnsureUnique(rows, "starting_employees.csv", item => item.InstanceId.ToString(CultureInfo.InvariantCulture), table.Rows);
			return rows;
		}

		private static WorkPackageContentData[] ParseWorkPackages(string csv)
		{
			CsvTable table = ReadTable(csv, "work_packages.csv", WorkPackageColumns);
			WorkPackageContentData[] rows = table.Rows.Select(row => new WorkPackageContentData
			{
				Id = RequiredString(table, row, "id"),
				NameKey = RequiredString(table, row, "name_key"),
				RequiredResource = ResourceKind(table, row, "required_resource"),
				HumanRequired = Boolean01(table, row, "human_required")
			}).ToArray();

			EnsureUnique(rows, "work_packages.csv", item => item.Id, table.Rows);
			return rows;
		}

		private static BalanceContentData[] ParseBalance(string csv)
		{
			CsvTable table = ReadTable(csv, "balance.csv", BalanceColumns);
			BalanceContentData[] rows = table.Rows.Select(row => new BalanceContentData
			{
				Id = RequiredString(table, row, "id"),
				Value = LongInteger(table, row, "value"),
				Unit = RequiredString(table, row, "unit"),
				Source = RequiredString(table, row, "source")
			}).ToArray();

			EnsureUnique(rows, "balance.csv", item => item.Id, table.Rows);
			return rows;
		}

		private static RoleContentData[] ParseRoles(string csv)
		{
			CsvTable table = ReadTable(csv, "roles.csv", RoleColumns);
			RoleContentData[] rows = table.Rows.Select(row => new RoleContentData
			{
				Id = RequiredString(table, row, "id"),
				NameKey = RequiredString(table, row, "name_key"),
				MinimumEraId = RequiredString(table, row, "min_era_id"),
				Demo = Boolean01(table, row, "demo"),
				BaseSalary = Integer(table, row, "base_salary"),
				HireCost = Integer(table, row, "hire_cost"),
				DesignBasisPoints = Integer(table, row, "design_bp"),
				ProgrammingBasisPoints = Integer(table, row, "programming_bp"),
				ArtBasisPoints = Integer(table, row, "art_bp"),
				QaBasisPoints = Integer(table, row, "qa_bp"),
				SupportBasisPoints = Integer(table, row, "support_bp"),
				MarketingBasisPoints = Integer(table, row, "marketing_bp"),
				BuildBasisPoints = Integer(table, row, "build_bp"),
				ResearchBasisPoints = Integer(table, row, "research_bp")
			}).ToArray();

			EnsureUnique(rows, "roles.csv", item => item.Id, table.Rows);
			return rows;
		}

		public static EmployeeNameContentData[] ParseEmployeeNames(string csv, string sourceName = "employee_names.csv")
		{
			CsvTable table = ReadTable(csv, sourceName, EmployeeNameColumns);
			EmployeeNameContentData[] rows = table.Rows.Select(row => new EmployeeNameContentData
			{
				Id = RequiredString(table, row, "id"),
				Name = RequiredString(table, row, "name"),
				NameKind = NameKind(table, row, "name_kind")
			}).ToArray();

			EnsureUnique(rows, sourceName, item => item.Id, table.Rows);
			if (!rows.Any(item => item.NameKind == "given") || !rows.Any(item => item.NameKind == "family"))
				throw new ContentValidationException($"{sourceName}: the table must contain given and family names.");

			return rows;
		}

		private static ContentRegistry CreateRegistry(
			IEnumerable<OfficeContentData> offices,
			IEnumerable<FurnitureContentData> furniture,
			IEnumerable<FurnitureEffectContentData> effects,
			IEnumerable<StartingFurnitureContentData> startingFurniture,
			IEnumerable<StartingEmployeeContentData> startingEmployees,
			IEnumerable<WorkPackageContentData> workPackages,
			IEnumerable<BalanceContentData> balance,
			IEnumerable<EmployeeNameContentData> employeeNames,
			IEnumerable<RoleContentData> roles
		)
		{
			return new ContentRegistry(
				offices.Select(item => item.ToDefinition()),
				furniture.Select(item => item.ToDefinition()),
				effects.Select(item => item.ToDefinition()),
				startingFurniture.Select(item => item.ToDefinition()),
				startingEmployees.Select(item => item.ToDefinition()),
				workPackages.Select(item => item.ToDefinition()),
				balance.Select(item => item.ToDefinition()),
				employeeNames.Select(item => item.ToDefinition()),
				roles.Select(item => item.ToDefinition())
			);
		}

		private static CsvTable ReadTable(string csv, string sourceName, IReadOnlyList<string> expectedColumns)
		{
			List<CsvRecord> records = ParseRecords(csv, sourceName);
			if (records.Count == 0)
				throw new ContentValidationException($"{sourceName}:1: the table is empty.");

			CsvRecord header = records[0];
			Dictionary<string, int> columnIndexes = new(StringComparer.Ordinal);
			for (int index = 0; index < header.Values.Length; index++)
			{
				string column = header.Values[index].Trim().TrimStart('\uFEFF');
				if (string.IsNullOrWhiteSpace(column))
					throw Error(sourceName, header.Line, "column name is empty");
				if (!expectedColumns.Contains(column))
					throw Error(sourceName, header.Line, $"unknown column '{column}'");
				if (!columnIndexes.TryAdd(column, index))
					throw Error(sourceName, header.Line, $"duplicate column '{column}'");
			}

			foreach (string expectedColumn in expectedColumns)
			{
				if (!columnIndexes.ContainsKey(expectedColumn))
					throw Error(sourceName, header.Line, $"missing column '{expectedColumn}'");
			}

			List<CsvRecord> rows = records.Skip(1).ToList();
			foreach (CsvRecord row in rows)
			{
				if (row.Values.Length != header.Values.Length)
					throw Error(sourceName, row.Line, $"expected {header.Values.Length} fields, found {row.Values.Length}");
			}

			return new CsvTable(sourceName, columnIndexes, rows);
		}

		private static List<CsvRecord> ParseRecords(string csv, string sourceName)
		{
			if (csv == null)
				throw new ArgumentNullException(nameof(csv));

			List<CsvRecord> records = new();
			List<string> values = new();
			StringBuilder value = new();
			bool insideQuotes = false;
			bool afterQuote = false;
			int line = 1;
			int recordLine = 1;
			for (int index = 0; index < csv.Length; index++)
			{
				char character = csv[index];
				if (insideQuotes)
				{
					if (character == '"')
					{
						if (index + 1 < csv.Length && csv[index + 1] == '"')
						{
							value.Append('"');
							index++;
						}
						else
						{
							insideQuotes = false;
							afterQuote = true;
						}
						continue;
					}

					value.Append(character);
					if (character == '\n')
						line++;
					continue;
				}

				if (afterQuote && character != ',' && character != '\r' && character != '\n' && !char.IsWhiteSpace(character))
					throw Error(sourceName, line, "unexpected character after a quoted field");

				if (character == '"')
				{
					if (value.Length != 0)
						throw Error(sourceName, line, "quote found inside an unquoted field");

					insideQuotes = true;
					afterQuote = false;
				}
				else if (character == ',')
				{
					values.Add(value.ToString().Trim());
					value.Clear();
					afterQuote = false;
				}
				else if (character == '\r' || character == '\n')
				{
					values.Add(value.ToString().Trim());
					value.Clear();
					if (values.Count > 1 || values[0].Length > 0)
						records.Add(new CsvRecord(recordLine, values.ToArray()));
					values.Clear();
					if (character == '\r' && index + 1 < csv.Length && csv[index + 1] == '\n')
						index++;
					line++;
					recordLine = line;
					afterQuote = false;
				}
				else
				{
					value.Append(character);
				}
			}

			if (insideQuotes)
				throw Error(sourceName, recordLine, "quoted field is not terminated");

			if (value.Length > 0 || values.Count > 0)
			{
				values.Add(value.ToString().Trim());
				if (values.Count > 1 || values[0].Length > 0)
					records.Add(new CsvRecord(recordLine, values.ToArray()));
			}

			return records;
		}

		private static FurnitureApproachSide ApproachSide(CsvTable table, CsvRecord row, string column) =>
			RequiredString(table, row, column) switch
			{
				"none" => FurnitureApproachSide.None,
				"south" => FurnitureApproachSide.South,
				string value => throw Error(table.SourceName, row.Line, $"unknown {column} value '{value}'")
			};

		private static FurnitureCategory Category(CsvTable table, CsvRecord row, string column) =>
			RequiredString(table, row, column) switch
			{
				"work" => FurnitureCategory.Work,
				"qa" => FurnitureCategory.QualityAssurance,
				"comfort" => FurnitureCategory.Comfort,
				"training" => FurnitureCategory.Training,
				"infrastructure" => FurnitureCategory.Infrastructure,
				"decor" => FurnitureCategory.Decor,
				string value => throw Error(table.SourceName, row.Line, $"unknown {column} value '{value}'")
			};

		private static string NameKind(CsvTable table, CsvRecord row, string column) =>
			RequiredString(table, row, column) switch
			{
				"given" => "given",
				"family" => "family",
				string value => throw Error(table.SourceName, row.Line, $"unknown {column} value '{value}'")
			};

		private static FurnitureEffectKind EffectKind(CsvTable table, CsvRecord row, string column) =>
			RequiredString(table, row, column) switch
			{
				"adjacency_speed" => FurnitureEffectKind.AdjacencySpeed,
				"comfort" => FurnitureEffectKind.Comfort,
				"quiet_zone" => FurnitureEffectKind.QuietZone,
				"noise_shield" => FurnitureEffectKind.NoiseShield,
				"synergy" => FurnitureEffectKind.Synergy,
				"forecast_precision" => FurnitureEffectKind.ForecastPrecision,
				"rest_recovery" => FurnitureEffectKind.RestRecovery,
				string value => throw Error(table.SourceName, row.Line, $"unknown {column} value '{value}'")
			};

		private static WorkResourceKind ResourceKind(CsvTable table, CsvRecord row, string column) =>
			RequiredString(table, row, column) switch
			{
				"none" => WorkResourceKind.None,
				"desk" => WorkResourceKind.Desk,
				"qa" => WorkResourceKind.Qa,
				"robot_service" => WorkResourceKind.RobotService,
				string value => throw Error(table.SourceName, row.Line, $"unknown {column} value '{value}'")
			};

		private static string RequiredString(CsvTable table, CsvRecord row, string column)
		{
			string value = table.Value(row, column);
			if (string.IsNullOrWhiteSpace(value))
				throw Error(table.SourceName, row.Line, $"'{column}' is required");

			return value;
		}

		private static int PositiveInteger(CsvTable table, CsvRecord row, string column)
		{
			int value = Integer(table, row, column);
			if (value <= 0)
				throw Error(table.SourceName, row.Line, $"'{column}' must be greater than zero");

			return value;
		}

		private static int Integer(CsvTable table, CsvRecord row, string column)
		{
			string value = RequiredString(table, row, column);
			if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
				throw Error(table.SourceName, row.Line, $"'{column}' is not a valid 32-bit integer: '{value}'");

			return result;
		}

		private static long LongInteger(CsvTable table, CsvRecord row, string column)
		{
			string value = RequiredString(table, row, column);
			if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long result))
				throw Error(table.SourceName, row.Line, $"'{column}' is not a valid 64-bit integer: '{value}'");

			return result;
		}

		private static bool Boolean01(CsvTable table, CsvRecord row, string column) => RequiredString(table, row, column) switch
		{
			"0" => false,
			"1" => true,
			string value => throw Error(table.SourceName, row.Line, $"'{column}' must be 0 or 1, found '{value}'")
		};

		private static void EnsureUnique<T>(IReadOnlyList<T> rows, string sourceName, Func<T, string> getId,
			IReadOnlyList<CsvRecord> records)
		{
			Dictionary<string, int> firstLineById = new(StringComparer.Ordinal);
			for (int index = 0; index < rows.Count; index++)
			{
				string id = getId(rows[index]);
				if (firstLineById.TryGetValue(id, out int firstLine))
					throw Error(sourceName, records[index].Line, $"duplicate ID '{id}' (first declared at line {firstLine})");

				firstLineById.Add(id, records[index].Line);
			}
		}

		private static string ReadFile(string dataDirectory, string fileName)
		{
			string path = Path.Combine(dataDirectory, fileName);
			if (!File.Exists(path))
				throw new ContentValidationException($"{path}:1: file is missing");

			return File.ReadAllText(path, Encoding.UTF8);
		}

		private static void EnsureAssetFolder(string assetPath)
		{
			string folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
			if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
				return;

			string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
			string folderName = Path.GetFileName(folder);
			if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent))
				throw new InvalidOperationException($"The parent asset folder for '{assetPath}' does not exist.");

			AssetDatabase.CreateFolder(parent, folderName);
		}

		private static ContentValidationException Error(string sourceName, int line, string message) =>
			new($"{sourceName}:{line}: {message}.");

		private sealed class CsvRecord
		{
			public int Line { get; }
			public string[] Values { get; }

			public CsvRecord(int line, string[] values)
			{
				Line = line;
				Values = values;
			}
		}

		private sealed class CsvTable
		{
			private readonly IReadOnlyDictionary<string, int> _columnIndexes;
			public string SourceName { get; }
			public IReadOnlyList<CsvRecord> Rows { get; }

			public CsvTable(string sourceName, IReadOnlyDictionary<string, int> columnIndexes, IReadOnlyList<CsvRecord> rows)
			{
				SourceName = sourceName;
				_columnIndexes = columnIndexes;
				Rows = rows;
			}

			public string Value(CsvRecord row, string column) => row.Values[_columnIndexes[column]];
		}
	}
}