using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using RD.Corporation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RD.Corporation.Editor
{
	public sealed class GameDataValidationSummary
	{
		public int TableCount { get; }
		public int RowCount { get; }

		public GameDataValidationSummary(int tableCount, int rowCount)
		{
			TableCount = tableCount;
			RowCount = rowCount;
		}
	}

	public static class GameDataContentValidator
	{
		private static readonly string[] ManifestColumns = { "file", "data_rows", "primary_key" };
		private static readonly string[] SchemaColumns =
		{
			"table", "column", "type", "primary_key_part", "nullable_dash", "foreign_key"
		};
		private static readonly string[] LocalizationColumns = { "key" };

		[MenuItem("Tools/RD Corporation/Validate GameData")]
		public static void ValidateProjectGameData()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			GameDataValidationSummary summary = ValidateDirectory(Path.Combine(projectRoot, "GameData"));
			Debug.Log($"GameData validation passed: {summary.TableCount} tables, {summary.RowCount} rows.");
		}

		public static GameDataValidationSummary ValidateDirectory(string dataDirectory)
		{
			if (string.IsNullOrWhiteSpace(dataDirectory))
				throw new ArgumentException("A GameData directory is required.", nameof(dataDirectory));
			if (!Directory.Exists(dataDirectory))
				throw new ContentValidationException($"GameData directory '{dataDirectory}' is missing.");

			Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);
			foreach (string path in Directory.GetFiles(dataDirectory, "*.csv", SearchOption.TopDirectoryOnly))
				files.Add(Path.GetFileName(path), File.ReadAllText(path, Encoding.UTF8));

			return ValidateFiles(files);
		}

		public static GameDataValidationSummary ValidateFiles(IReadOnlyDictionary<string, string> sourceFiles)
		{
			if (sourceFiles == null)
				throw new ArgumentNullException(nameof(sourceFiles));

			Dictionary<string, string> files = NormalizeFiles(sourceFiles);
			CsvDocument manifestDocument = ParseRequiredFile(files, "manifest.csv", ManifestColumns);
			CsvDocument schemaDocument = ParseRequiredFile(files, "schema_columns.csv", SchemaColumns);
			List<ManifestEntry> manifest = ParseManifest(manifestDocument);
			Dictionary<string, List<ColumnDefinition>> schema = ParseSchema(schemaDocument);
			ValidateSchemaAgainstManifest(schema, manifest);
			ValidateManifestFiles(files, manifest);

			Dictionary<string, DataTable> tables = new(StringComparer.Ordinal);
			foreach (ManifestEntry entry in manifest.Where(item => item.TableName != "localization"))
			{
				List<ColumnDefinition> columns = schema[entry.TableName];
				CsvDocument document = ParseRequiredFile(files, entry.FileName, columns.Select(item => item.Name).ToArray());
				DataTable table = ValidateTable(entry, columns, document);
				tables.Add(entry.TableName, table);
			}

			ManifestEntry localizationEntry = manifest.SingleOrDefault(item => item.TableName == "localization");
			if (localizationEntry == null)
				throw Error("manifest.csv", 1, "the manifest is missing localization.csv");

			DataTable languages = GetRequiredTable(tables, "languages", "manifest.csv", 1);
			DataTable localization = ValidateLocalization(localizationEntry, files, languages);
			tables.Add("localization", localization);

			ValidateForeignKeys(tables);
			ValidateCrossTableRules(tables);

			return new GameDataValidationSummary(tables.Count, tables.Values.Sum(table => table.Rows.Count));
		}

		private static Dictionary<string, string> NormalizeFiles(IReadOnlyDictionary<string, string> sourceFiles)
		{
			Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);
			foreach (KeyValuePair<string, string> sourceFile in sourceFiles)
			{
				string fileName = Path.GetFileName(sourceFile.Key);
				if (string.IsNullOrWhiteSpace(fileName) || !fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
					throw new ContentValidationException($"'{sourceFile.Key}' is not a CSV file name.");
				if (!files.TryAdd(fileName, sourceFile.Value))
					throw new ContentValidationException($"GameData contains duplicate file name '{fileName}'.");
			}

			return files;
		}

		private static CsvDocument ParseRequiredFile(
			IReadOnlyDictionary<string, string> files,
			string fileName,
			IReadOnlyList<string> expectedHeaders
		)
		{
			if (!files.TryGetValue(fileName, out string content) || content == null)
				throw Error(fileName, 1, "file is missing");

			CsvDocument document = ParseCsv(content, fileName);
			EnsureHeaders(document, fileName, expectedHeaders);
			return document;
		}

		private static void EnsureHeaders(CsvDocument document, string sourceName, IReadOnlyList<string> expectedHeaders)
		{
			if (document.Headers.Length != expectedHeaders.Count)
				throw Error(sourceName, 1, $"expected {expectedHeaders.Count} columns, found {document.Headers.Length}");

			HashSet<string> expected = new(expectedHeaders, StringComparer.Ordinal);
			HashSet<string> actual = new(StringComparer.Ordinal);
			foreach (string header in document.Headers)
			{
				if (string.IsNullOrWhiteSpace(header))
					throw Error(sourceName, 1, "column name is empty");
				if (!expected.Contains(header))
					throw Error(sourceName, 1, $"unknown column '{header}'");
				if (!actual.Add(header))
					throw Error(sourceName, 1, $"duplicate column '{header}'");
			}

			foreach (string header in expectedHeaders)
			{
				if (!actual.Contains(header))
					throw Error(sourceName, 1, $"missing column '{header}'");
			}
		}

		private static List<ManifestEntry> ParseManifest(CsvDocument document)
		{
			List<ManifestEntry> entries = new();
			HashSet<string> fileNames = new(StringComparer.OrdinalIgnoreCase);
			foreach (CsvRow row in document.Rows)
			{
				string fileName = row.Values[0];
				if (string.IsNullOrWhiteSpace(fileName) || !fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ||
					!StringComparer.OrdinalIgnoreCase.Equals(Path.GetFileName(fileName), fileName))
					throw Error("manifest.csv", row.Line, "file must be a CSV file name without a path");
				if (!fileNames.Add(fileName))
					throw Error("manifest.csv", row.Line, $"duplicate file '{fileName}'");

				if (!int.TryParse(row.Values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rowCount) || rowCount < 0)
					throw Error("manifest.csv", row.Line, $"invalid data row count '{row.Values[1]}' for '{fileName}'");

				string[] primaryKey = row.Values[2].Split('+');
				if (primaryKey.Length == 0 || primaryKey.Any(string.IsNullOrWhiteSpace))
					throw Error("manifest.csv", row.Line, $"invalid primary key for '{fileName}'");

				entries.Add(new ManifestEntry(fileName, rowCount, primaryKey, row.Line));
			}

			if (entries.Count == 0)
				throw Error("manifest.csv", 1, "the manifest is empty");

			return entries;
		}

		private static Dictionary<string, List<ColumnDefinition>> ParseSchema(CsvDocument document)
		{
			Dictionary<string, List<ColumnDefinition>> schema = new(StringComparer.Ordinal);
			HashSet<string> columnIds = new(StringComparer.Ordinal);
			foreach (CsvRow row in document.Rows)
			{
				string tableName = row.Values[0];
				string columnName = row.Values[1];
				string type = row.Values[2];
				if (string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(columnName))
					throw Error("schema_columns.csv", row.Line, "table and column are required");
				if (type != "string" && type != "int64" && type != "bool01")
					throw Error("schema_columns.csv", row.Line, $"unknown type '{type}'");
				if (!int.TryParse(row.Values[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int keyPart) ||
					(keyPart != 0 && keyPart != 1))
					throw Error("schema_columns.csv", row.Line, $"invalid primary_key_part '{row.Values[3]}'");
				if (row.Values[4] != "0" && row.Values[4] != "1")
					throw Error("schema_columns.csv", row.Line, $"nullable_dash must be 0 or 1, found '{row.Values[4]}'");

				string columnId = $"{tableName}.{columnName}";
				if (!columnIds.Add(columnId))
					throw Error("schema_columns.csv", row.Line, $"duplicate column '{columnId}'");

				if (!schema.TryGetValue(tableName, out List<ColumnDefinition> columns))
				{
					columns = new List<ColumnDefinition>();
					schema.Add(tableName, columns);
				}

				columns.Add(new ColumnDefinition(columnName, type, keyPart, row.Values[4] == "1", row.Values[5], row.Line));
			}

			return schema;
		}

		private static void ValidateSchemaAgainstManifest(
			IReadOnlyDictionary<string, List<ColumnDefinition>> schema,
			IReadOnlyList<ManifestEntry> manifest
		)
		{
			HashSet<string> manifestTables = new(manifest.Select(entry => entry.TableName), StringComparer.Ordinal);
			foreach (ManifestEntry entry in manifest)
			{
				if (entry.TableName == "localization")
				{
					if (schema.ContainsKey(entry.TableName))
						throw Error("schema_columns.csv", 1, "localization columns are defined by languages.csv, not schema_columns.csv");
					if (entry.PrimaryKeyColumns.Length != 1 || entry.PrimaryKeyColumns[0] != "key")
						throw Error("manifest.csv", entry.Line, "localization.csv must use 'key' as its primary key");
					continue;
				}

				if (!schema.TryGetValue(entry.TableName, out List<ColumnDefinition> columns))
					throw Error("schema_columns.csv", 1, $"table '{entry.TableName}' from the manifest has no column definitions");

				HashSet<string> schemaKey = new(columns.Where(column => column.PrimaryKeyPart == 1)
					.Select(column => column.Name), StringComparer.Ordinal);
				if (schemaKey.Count != entry.PrimaryKeyColumns.Length ||
					entry.PrimaryKeyColumns.Any(columnName => !schemaKey.Contains(columnName)))
					throw Error("manifest.csv", entry.Line,
						$"primary key for '{entry.FileName}' does not match schema_columns.csv");
			}

			foreach (string tableName in schema.Keys)
			{
				if (!manifestTables.Contains(tableName))
					throw Error("schema_columns.csv", schema[tableName][0].Line,
						$"table '{tableName}' is missing from manifest.csv");
			}

			foreach (List<ColumnDefinition> columns in schema.Values)
			{
				foreach (ColumnDefinition column in columns)
				{
					if (column.ForeignKey == "-")
						continue;

					string[] target = column.ForeignKey.Split('.');
					if (target.Length != 2 || string.IsNullOrWhiteSpace(target[0]) || string.IsNullOrWhiteSpace(target[1]))
						throw Error("schema_columns.csv", column.Line,
							$"invalid foreign_key '{column.ForeignKey}' for '{column.Name}'");

					if (target[0] == "localization" && target[1] == "key")
						continue;

					if (!schema.TryGetValue(target[0], out List<ColumnDefinition> targetColumns) ||
						!targetColumns.Any(targetColumn => targetColumn.Name == target[1] && targetColumn.PrimaryKeyPart > 0))
						throw Error("schema_columns.csv", column.Line,
							$"foreign_key '{column.ForeignKey}' does not reference a primary key");
				}
			}
		}

		private static void ValidateManifestFiles(IReadOnlyDictionary<string, string> files, IReadOnlyList<ManifestEntry> manifest)
		{
			HashSet<string> expectedFiles = new(manifest.Select(entry => entry.FileName), StringComparer.OrdinalIgnoreCase)
			{
				"manifest.csv",
				"schema_columns.csv"
			};

			foreach (string expectedFile in expectedFiles)
			{
				if (!files.ContainsKey(expectedFile))
					throw Error(expectedFile, 1, "file is missing");
			}

			foreach (string fileName in files.Keys)
			{
				if (!expectedFiles.Contains(fileName))
					throw Error(fileName, 1, "CSV file is not listed in manifest.csv");
			}
		}

		private static DataTable ValidateTable(
			ManifestEntry entry,
			IReadOnlyList<ColumnDefinition> columns,
			CsvDocument document
		)
		{
			Dictionary<string, int> headerIndexes = document.Headers
				.Select((header, index) => new { header, index })
				.ToDictionary(item => item.header, item => item.index, StringComparer.Ordinal);
			DataTable table = new(entry, columns, document.Headers, document.Rows, headerIndexes);
			if (table.Rows.Count != entry.ExpectedRows)
				throw Error(entry.FileName, 1,
					$"manifest expects {entry.ExpectedRows} data rows, found {table.Rows.Count}");

			HashSet<string> primaryKeys = new(StringComparer.Ordinal);
			foreach (CsvRow row in table.Rows)
			{
				foreach (ColumnDefinition column in columns)
				{
					string value = table.Value(row, column.Name);
					ValidateValue(table, row, column, value);
				}

				string primaryKey = table.PrimaryKey(row);
				if (!primaryKeys.Add(primaryKey))
					throw RowError(table, row, entry.PrimaryKeyColumns[0], $"duplicate primary key '{primaryKey}'");
			}

			return table;
		}

		private static void ValidateValue(DataTable table, CsvRow row, ColumnDefinition column, string value)
		{
			if (value == "-" && column.NullableDash)
				return;
			if (string.IsNullOrWhiteSpace(value))
				throw RowError(table, row, column.Name, "value is required");
			if (value == "-")
				throw RowError(table, row, column.Name, "dash is not allowed for this column");

			if (column.Type == "int64")
			{
				if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long number))
					throw RowError(table, row, column.Name, $"'{value}' is not a valid 64-bit integer");

				if (number < 0 && !AllowsNegativeValue(table, row, column.Name))
					throw RowError(table, row, column.Name, $"'{value}' must be non-negative");

				ValidateNumericRange(table, row, column.Name, number);
			}
			else if (column.Type == "bool01" && value != "0" && value != "1")
			{
				throw RowError(table, row, column.Name, $"expected 0 or 1, found '{value}'");
			}
		}

		private static bool AllowsNegativeValue(DataTable table, CsvRow row, string columnName)
		{
			if (table.TableName == "balance" && columnName == "value")
				return table.Value(row, "id").EndsWith("_min", StringComparison.Ordinal);

			if (table.TableName == "traits" && columnName == "amount_bp")
				return true;

			return table.TableName == "event_effects" && columnName == "amount" &&
				table.Value(row, "effect_type").IndexOf("delta", StringComparison.Ordinal) >= 0;
		}

		private static void ValidateNumericRange(DataTable table, CsvRow row, string columnName, long value)
		{
			long minimum = long.MinValue;
			long maximum = long.MaxValue;
			string requirement = null;

			if (columnName == "width" || columnName == "depth")
			{
				minimum = 1;
				requirement = "at least 1";
			}
			else if (columnName == "rotation" || columnName == "reserved_entrance_rotation")
			{
				minimum = 0;
				maximum = 3;
				requirement = "between 0 and 3";
			}
			else if (columnName == "motivation" || columnName == "fatigue" || columnName == "normalized_score" ||
				columnName == "base_quality")
			{
				minimum = 0;
				maximum = 100;
				requirement = "between 0 and 100";
			}
			else if (columnName.EndsWith("_share_bp", StringComparison.Ordinal))
			{
				minimum = 0;
				maximum = 10000;
				requirement = "between 0 and 10000 basis points";
			}
			else if (columnName == "skill_level" || columnName == "target_level" || columnName == "level")
			{
				minimum = 1;
				requirement = "at least 1";
			}

			if (value < minimum || value > maximum)
				throw RowError(table, row, columnName, $"'{value}' must be {requirement}");
		}

		private static DataTable ValidateLocalization(
			ManifestEntry entry,
			IReadOnlyDictionary<string, string> files,
			DataTable languages
		)
		{
			List<string> languageIds = languages.Rows.Select(row => languages.Value(row, "id")).ToList();
			string[] expectedHeaders = LocalizationColumns.Concat(languageIds).ToArray();
			CsvDocument document = ParseRequiredFile(files, entry.FileName, expectedHeaders);
			DataTable table = new(entry, Array.Empty<ColumnDefinition>(), document.Headers, document.Rows,
				document.Headers.Select((header, index) => new { header, index })
					.ToDictionary(item => item.header, item => item.index, StringComparer.Ordinal));
			if (table.Rows.Count != entry.ExpectedRows)
				throw Error(entry.FileName, 1,
					$"manifest expects {entry.ExpectedRows} data rows, found {table.Rows.Count}");

			HashSet<string> keys = new(StringComparer.Ordinal);
			foreach (CsvRow row in table.Rows)
			{
				string key = table.Value(row, "key");
				if (string.IsNullOrWhiteSpace(key) || key == "-")
					throw RowError(table, row, "key", "localization key is required");
				if (!keys.Add(key))
					throw RowError(table, row, "key", $"duplicate localization key '{key}'");

				foreach (CsvRow language in languages.Rows)
				{
					string languageId = languages.Value(language, "id");
					if (languages.Value(language, "enabled_initial") == "1" &&
						string.IsNullOrWhiteSpace(table.Value(row, languageId)))
						throw RowError(table, row, languageId, $"translation is required for enabled language '{languageId}'");
				}
			}

			return table;
		}

		private static void ValidateForeignKeys(IReadOnlyDictionary<string, DataTable> tables)
		{
			foreach (DataTable table in tables.Values)
			{
				foreach (ColumnDefinition column in table.Columns)
				{
					if (column.ForeignKey == "-")
						continue;

					string[] target = column.ForeignKey.Split('.');
					DataTable targetTable = tables[target[0]];
					HashSet<string> targetValues = new(targetTable.Rows.Select(row => targetTable.Value(row, target[1])),
						StringComparer.Ordinal);

					foreach (CsvRow row in table.Rows)
					{
						string value = table.Value(row, column.Name);
						if (column.NullableDash && value == "-")
							continue;
						if (!targetValues.Contains(value))
							throw RowError(table, row, column.Name,
								$"unknown reference '{value}' for {column.ForeignKey}");
					}
				}
			}
		}

		private static void ValidateCrossTableRules(IReadOnlyDictionary<string, DataTable> tables)
		{
			DataTable offices = GetRequiredTable(tables, "offices", "schema_columns.csv", 1);
			foreach (CsvRow row in offices.Rows)
			{
				long width = offices.LongValue(row, "width");
				long depth = offices.LongValue(row, "depth");
				long entranceX = offices.LongValue(row, "entrance_x");
				long entranceZ = offices.LongValue(row, "entrance_z");
				if (entranceX < 0 || entranceX >= width)
					throw RowError(offices, row, "entrance_x", $"'{entranceX}' is outside office width {width}");
				if (entranceZ < 0 || entranceZ >= depth)
					throw RowError(offices, row, "entrance_z", $"'{entranceZ}' is outside office depth {depth}");
			}

			DataTable furniture = GetRequiredTable(tables, "furniture", "schema_columns.csv", 1);
			HashSet<string> furnitureCategories = new(StringComparer.Ordinal)
			{
				"work", "qa", "comfort", "training", "infrastructure", "decor"
			};
			foreach (CsvRow row in furniture.Rows)
			{
				string category = furniture.Value(row, "category");
				if (!furnitureCategories.Contains(category))
					throw RowError(furniture, row, "category", $"unknown furniture category '{category}'");
			}

			int demoFurnitureCount = furniture.Rows.Count(row => furniture.LongValue(row, "demo") == 1);
			if (demoFurnitureCount != 10)
				throw Error(furniture.Entry.FileName, 1, $"the demo furniture catalog must contain exactly 10 records, found {demoFurnitureCount}");

			DataTable balance = GetRequiredTable(tables, "balance", "schema_columns.csv", 1);
			Dictionary<string, (long value, CsvRow row)> balanceValues = balance.Rows.ToDictionary(
				row => balance.Value(row, "id"), row => (balance.LongValue(row, "value"), row), StringComparer.Ordinal);
			foreach (KeyValuePair<string, (long value, CsvRow row)> item in balanceValues)
			{
				if (!item.Key.EndsWith("_min", StringComparison.Ordinal))
					continue;

				string maximumId = item.Key.Substring(0, item.Key.Length - 4) + "_max";
				if (balanceValues.TryGetValue(maximumId, out (long value, CsvRow row) maximum) && item.Value.value > maximum.value)
					throw RowError(balance, item.Value.row, "value",
						$"minimum '{item.Value.value}' exceeds '{maximum.value}' from '{maximumId}'");
			}

			ValidateStartingLayout(tables, offices);
		}

		private static void ValidateStartingLayout(IReadOnlyDictionary<string, DataTable> tables, DataTable offices)
		{
			if (!tables.TryGetValue("starting_furniture", out DataTable placements) ||
				!tables.TryGetValue("furniture", out DataTable furniture) ||
				!tables.TryGetValue("starting_employees", out DataTable employees))
				return;

			CsvRow garage = offices.Rows.SingleOrDefault(row => offices.Value(row, "id") == "garage");
			if (garage == null)
				return;

			DataTable office = offices;
			long officeWidth = office.LongValue(garage, "width");
			long officeDepth = office.LongValue(garage, "depth");
			long entranceX = office.LongValue(garage, "entrance_x");
			long entranceZ = office.LongValue(garage, "entrance_z");
			Dictionary<long, (CsvRow row, DataTable table)> placementById = new();
			Dictionary<string, CsvRow> furnitureById = furniture.Rows.ToDictionary(
				row => furniture.Value(row, "id"), row => row, StringComparer.Ordinal);
			HashSet<(long x, long z)> occupiedCells = new();

			foreach (CsvRow placement in placements.Rows)
			{
				long instanceId = placements.LongValue(placement, "instance_id");
				long x = placements.LongValue(placement, "x");
				long z = placements.LongValue(placement, "z");
				long rotation = placements.LongValue(placement, "rotation");
				string furnitureId = placements.Value(placement, "furniture_id");
				CsvRow definition = furnitureById[furnitureId];
				long width = furniture.LongValue(definition, "width");
				long depth = furniture.LongValue(definition, "depth");
				if (rotation % 2 != 0)
					(width, depth) = (depth, width);

				if (x + width > officeWidth || z + depth > officeDepth)
					throw RowError(placements, placement, "x",
						$"furniture '{furnitureId}' footprint {width}x{depth} is outside starting office 'garage' ({officeWidth}x{officeDepth})");

				for (long cellX = x; cellX < x + width; cellX++)
				{
					for (long cellZ = z; cellZ < z + depth; cellZ++)
					{
						if (cellX == entranceX && cellZ == entranceZ)
							throw RowError(placements, placement, "furniture_id", $"furniture '{furnitureId}' blocks the office entrance");
						if (!occupiedCells.Add((cellX, cellZ)))
							throw RowError(placements, placement, "furniture_id", $"furniture '{furnitureId}' overlaps another starting item");
					}
				}

				placementById.Add(instanceId, (placement, furniture));
			}

			foreach (CsvRow employee in employees.Rows)
			{
				long deskInstanceId = employees.LongValue(employee, "desk_instance_id");
				if (!placementById.TryGetValue(deskInstanceId, out (CsvRow row, DataTable table) placement))
					continue;

				string furnitureId = placements.Value(placement.row, "furniture_id");
				CsvRow definition = furnitureById[furnitureId];
				if (furniture.LongValue(definition, "desk_slots") <= 0)
					throw RowError(employees, employee, "desk_instance_id",
						$"starting furniture instance '{deskInstanceId}' ('{furnitureId}') is not a desk");
			}
		}

		private static DataTable GetRequiredTable(IReadOnlyDictionary<string, DataTable> tables, string tableName,
			string sourceName, int line)
		{
			if (!tables.TryGetValue(tableName, out DataTable table))
				throw Error(sourceName, line, $"required table '{tableName}' is missing");

			return table;
		}

		private static CsvDocument ParseCsv(string csv, string sourceName)
		{
			if (csv == null)
				throw new ContentValidationException($"{sourceName}:1: file contents are null");

			List<CsvRow> records = new();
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
					if (character == '\r' && index + 1 < csv.Length && csv[index + 1] == '\n')
						continue;

					values.Add(value.ToString().Trim());
					AddCsvRecord(records, values, recordLine);
					values = new List<string>();
					value.Clear();
					afterQuote = false;
					line++;
					recordLine = line;
				}
				else
				{
					value.Append(character);
				}
			}

			if (insideQuotes)
				throw Error(sourceName, recordLine, "quoted field is not closed");
			if (values.Count > 0 || value.Length > 0 || afterQuote)
			{
				values.Add(value.ToString().Trim());
				AddCsvRecord(records, values, recordLine);
			}

			if (records.Count == 0)
				throw Error(sourceName, 1, "the table is empty");

			string[] headers = records[0].Values;
			if (headers.Length > 0)
				headers[0] = headers[0].TrimStart('\uFEFF');

			return new CsvDocument(headers, records.Skip(1).ToList(), sourceName);
		}

		private static void AddCsvRecord(List<CsvRow> records, List<string> values, int line)
		{
			if (values.Count > 1 || values[0].Length > 0)
				records.Add(new CsvRow(line, values.ToArray()));
		}

		private static ContentValidationException RowError(DataTable table, CsvRow row, string column, string message)
		{
			return new ContentValidationException(
				$"{table.Entry.FileName}:{row.Line} (ID '{table.StableId(row)}') column '{column}': {message}.");
		}

		private static ContentValidationException Error(string sourceName, int line, string message) =>
			new($"{sourceName}:{line}: {message}.");

		private sealed class CsvDocument
		{
			public string[] Headers { get; }
			public IReadOnlyList<CsvRow> Rows { get; }

			public CsvDocument(string[] headers, IReadOnlyList<CsvRow> rows, string sourceName)
			{
				Headers = headers;
				Rows = rows;
				foreach (CsvRow row in rows)
				{
					if (row.Values.Length != headers.Length)
						throw Error(sourceName, row.Line, $"expected {headers.Length} fields, found {row.Values.Length}");
				}
			}
		}

		private sealed class CsvRow
		{
			public int Line { get; }
			public string[] Values { get; }

			public CsvRow(int line, string[] values)
			{
				Line = line;
				Values = values;
			}
		}

		private sealed class ManifestEntry
		{
			public string FileName { get; }
			public string TableName { get; }
			public int ExpectedRows { get; }
			public string[] PrimaryKeyColumns { get; }
			public int Line { get; }

			public ManifestEntry(string fileName, int expectedRows, string[] primaryKeyColumns, int line)
			{
				FileName = fileName;
				TableName = Path.GetFileNameWithoutExtension(fileName);
				ExpectedRows = expectedRows;
				PrimaryKeyColumns = primaryKeyColumns;
				Line = line;
			}
		}

		private sealed class ColumnDefinition
		{
			public string Name { get; }
			public string Type { get; }
			public int PrimaryKeyPart { get; }
			public bool NullableDash { get; }
			public string ForeignKey { get; }
			public int Line { get; }

			public ColumnDefinition(string name, string type, int primaryKeyPart, bool nullableDash, string foreignKey, int line)
			{
				Name = name;
				Type = type;
				PrimaryKeyPart = primaryKeyPart;
				NullableDash = nullableDash;
				ForeignKey = foreignKey;
				Line = line;
			}
		}

		private sealed class DataTable
		{
			private readonly IReadOnlyDictionary<string, int> _headerIndexes;

			public ManifestEntry Entry { get; }
			public string TableName => Entry.TableName;
			public IReadOnlyList<ColumnDefinition> Columns { get; }
			public IReadOnlyList<CsvRow> Rows { get; }
			public string[] PrimaryKeyColumns => Entry.PrimaryKeyColumns;

			public DataTable(ManifestEntry entry, IReadOnlyList<ColumnDefinition> columns, string[] headers,
				IReadOnlyList<CsvRow> rows, IReadOnlyDictionary<string, int> headerIndexes)
			{
				Entry = entry;
				Columns = columns;
				Rows = rows;
				_headerIndexes = headerIndexes;
			}

			public string Value(CsvRow row, string columnName) => row.Values[_headerIndexes[columnName]];

			public long LongValue(CsvRow row, string columnName) =>
				long.Parse(Value(row, columnName), NumberStyles.Integer, CultureInfo.InvariantCulture);

			public string PrimaryKey(CsvRow row) => string.Join("+", PrimaryKeyColumns.Select(column => Value(row, column)));

			public string StableId(CsvRow row) => string.Join("/", PrimaryKeyColumns.Select(column => Value(row, column)));
		}
	}

	public sealed class GameDataBuildPreprocessor : IPreprocessBuildWithReport
	{
		public int callbackOrder => -1000;

		public void OnPreprocessBuild(BuildReport report)
		{
			try
			{
				string projectRoot = Directory.GetParent(Application.dataPath).FullName;
				GameDataContentValidator.ValidateDirectory(Path.Combine(projectRoot, "GameData"));
				ContentDefinitionsAsset.LoadRegistry();
			}
			catch (ContentValidationException exception)
			{
				throw new BuildFailedException(exception.Message);
			}
			catch (InvalidOperationException exception)
			{
				throw new BuildFailedException(exception.Message);
			}
		}
	}
}