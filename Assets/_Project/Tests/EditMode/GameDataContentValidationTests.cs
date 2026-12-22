using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RD.Corporation.Editor;
using UnityEngine;

namespace RD.Corporation.Tests
{
	public sealed class GameDataContentValidationTests
	{
		[Test]
		public void CurrentGameDataPassesBuildPreflightValidation()
		{
			Dictionary<string, string> files = LoadGameDataFiles();

			GameDataValidationSummary summary = GameDataContentValidator.ValidateFiles(files);

			Assert.That(summary.TableCount, Is.EqualTo(45));
			Assert.That(summary.RowCount, Is.GreaterThan(0));
		}

		[Test]
		public void BuildPreprocessorValidatesGameDataAndImportedRegistry()
		{
			GameDataBuildPreprocessor preprocessor = new();

			Assert.DoesNotThrow(() => preprocessor.OnPreprocessBuild(null));
		}

		[Test]
		public void InvalidReferenceReportsFileLineAndStableRecordId()
		{
			Dictionary<string, string> files = LoadGameDataFiles();
			files["genres.csv"] = files["genres.csv"].Replace(
				"puzzle,genre.puzzle,indie", "puzzle,genre.puzzle,missing_era");

			ContentValidationException exception = Assert.Throws<ContentValidationException>(() =>
				GameDataContentValidator.ValidateFiles(files));

			Assert.That(exception.Message, Does.Contain("genres.csv:2 (ID 'puzzle')"));
			Assert.That(exception.Message, Does.Contain("column 'min_era_id'"));
			Assert.That(exception.Message, Does.Contain("unknown reference 'missing_era'"));
		}

		[Test]
		public void DuplicatePrimaryKeyReportsFileLineAndStableRecordId()
		{
			Dictionary<string, string> files = LoadGameDataFiles();
			string[] rows = files["offices.csv"].Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
			string duplicateId = rows[1].Split(',')[0];
			rows[2] = rows[1];
			files["offices.csv"] = string.Join("\n", rows);

			ContentValidationException exception = Assert.Throws<ContentValidationException>(() =>
				GameDataContentValidator.ValidateFiles(files));

			Assert.That(exception.Message, Does.Contain($"offices.csv:3 (ID '{duplicateId}')"));
			Assert.That(exception.Message, Does.Contain($"duplicate primary key '{duplicateId}'"));
		}

		[Test]
		public void MissingLocalizationKeyReportsStableRecordId()
		{
			Dictionary<string, string> files = LoadGameDataFiles();
			files["genres.csv"] = files["genres.csv"].Replace(
				"puzzle,genre.puzzle,indie", "puzzle,genre.missing,indie");

			ContentValidationException exception = Assert.Throws<ContentValidationException>(() =>
				GameDataContentValidator.ValidateFiles(files));

			Assert.That(exception.Message, Does.Contain("genres.csv:2 (ID 'puzzle')"));
			Assert.That(exception.Message, Does.Contain("column 'name_key'"));
			Assert.That(exception.Message, Does.Contain("unknown reference 'genre.missing'"));
		}

		[Test]
		public void InvalidOfficeDimensionsReportStableRecordId()
		{
			Dictionary<string, string> files = LoadGameDataFiles();
			files["offices.csv"] = files["offices.csv"].Replace(
				"garage,office.garage,indie,1,9,6", "garage,office.garage,indie,1,0,6");

			ContentValidationException exception = Assert.Throws<ContentValidationException>(() =>
				GameDataContentValidator.ValidateFiles(files));

			Assert.That(exception.Message, Does.Contain("offices.csv:2 (ID 'garage')"));
			Assert.That(exception.Message, Does.Contain("column 'width'"));
			Assert.That(exception.Message, Does.Contain("at least 1"));
		}

		[Test]
		public void InvalidFurnitureCategoryReportsStableRecordId()
		{
			Dictionary<string, string> files = LoadGameDataFiles();
			files["furniture.csv"] = files["furniture.csv"].Replace(
				"furniture.desk,south,1,work", "furniture.desk,south,1,unlisted");

			ContentValidationException exception = Assert.Throws<ContentValidationException>(() =>
				GameDataContentValidator.ValidateFiles(files));

			Assert.That(exception.Message, Does.Contain("furniture.csv:2 (ID 'desk')"));
			Assert.That(exception.Message, Does.Contain("column 'category'"));
			Assert.That(exception.Message, Does.Contain("unknown furniture category 'unlisted'"));
		}

		private static Dictionary<string, string> LoadGameDataFiles()
		{
			string projectRoot = Directory.GetParent(Application.dataPath).FullName;
			string dataDirectory = Path.Combine(projectRoot, "GameData");
			Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);
			foreach (string path in Directory.GetFiles(dataDirectory, "*.csv"))
				files.Add(Path.GetFileName(path), File.ReadAllText(path));

			return files;
		}
	}
}