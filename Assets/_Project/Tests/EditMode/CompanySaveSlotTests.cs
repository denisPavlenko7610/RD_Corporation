using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using RD.Save;
using UnityEngine.TestTools;

namespace RD.Corporation.Tests
{
	public sealed class CompanySaveSlotTests
	{
		private string _directory;

		[SetUp]
		public void CreateDirectory()
		{
			_directory = Path.Combine(Path.GetTempPath(), "RD-Corporation-Tests", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_directory);
		}

		[TearDown]
		public void DeleteDirectory()
		{
			if (Directory.Exists(_directory))
			{
				Directory.Delete(_directory, recursive: true);
			}
		}

		[UnityTest]
		public IEnumerator ThreeSlotsKeepIndependentSnapshotsAndRejectOverflow() => WaitFor(VerifyIndependentSlots());

		[UnityTest]
		public IEnumerator BackupRecoveryRequiresConfirmationAndPreservesThePrimaryUntilOpened() => WaitFor(VerifyBackupRecovery());

		[UnityTest]
		public IEnumerator CorruptSaveIsNotReplacedWhenNoBackupExists() => WaitFor(VerifyCorruptSaveIsPreserved());

		[UnityTest]
		public IEnumerator DeleteRequiresConfirmation() => WaitFor(VerifyDeleteConfirmation());

		[UnityTest]
		public IEnumerator CompanyNamesEnforceLengthAndControlCharacterRules() => WaitFor(VerifyCompanyNameValidation());

		[UnityTest]
		public IEnumerator DemoAndFullEditionsKeepSlotDataIndependent() => WaitFor(VerifyEditionIsolation());

		[UnityTest]
		public IEnumerator SlotValidationUsesTheSelectedOfficeGrid() => WaitFor(VerifyOfficeGridValidation());

		private async Task VerifyOfficeGridValidation()
		{
			OfficeGridDefinition grid = new(9, 6, new GridCell(2, 1));
			CompanyState state = CompanySimulation.Create(1000, 42, null, grid);
			CompanySimulation simulation = new(state, RescueRules.Disabled, null, grid);
			Assert.That(simulation.PreviewPlacement(FurnitureKind.Desk, 4, 0, 2), Is.EqualTo(PlacementIssue.Valid));
			Assert.That(simulation.Build(FurnitureKind.Desk, 4, 0, 2), Is.True);

			CompanySaveSlots slots = new(_directory, grid);
			CompanySaveSlot slot = await slots.CreateSlotAsync("Grid Studio", state, 1000);
			CompanySaveSlot listed = (await slots.ListAsync()).Single(item => item.Id == slot.Id);
			Assert.That(listed.Status, Is.EqualTo(CompanySaveSlotStatus.Ready));

			CompanySave save = await slots.OpenSlotAsync(slot.Id, 1100, confirmBackupRecovery: false);
			CompanyState loaded = (await save.LoadAsync()).State;
			Assert.That(loaded.Furniture.Any(item => item.X == 4 && item.Z == 0), Is.True);
		}

		private async Task VerifyIndependentSlots()
		{
			CompanySaveSlots slots = new(_directory);
			CompanyState firstState = CompanySimulation.Create(1000, 42);
			Assert.That(new CompanySimulation(firstState).BuyQaStand(), Is.True);
			CompanySaveSlot first = await slots.CreateSlotAsync("First Studio", firstState, 1000);
			CompanySaveSlot second = await slots.CreateSlotAsync("Second Studio", CompanySimulation.Create(1000, 43), 1100);
			CompanySaveSlot third = await slots.CreateSlotAsync("Third Studio", CompanySimulation.Create(1000, 44), 1200);

			IReadOnlyList<CompanySaveSlot> listed = await slots.ListAsync();
			Assert.That(listed.Count, Is.EqualTo(3));
			Assert.That(listed.Select(slot => slot.Id).Distinct().Count(), Is.EqualTo(3));
			Assert.That(listed.Single(slot => slot.Id == first.Id).CreatedUtcSeconds, Is.EqualTo(1000));
			Assert.That(listed.Single(slot => slot.Id == second.Id).LastOpenedUtcSeconds, Is.EqualTo(1100));
			Assert.That((await slots.GetContinueSlotAsync()).Id, Is.EqualTo(third.Id));

			CompanySaveSlotsFullException fullSlots = null;
			try
			{
				await slots.CreateSlotAsync("Fourth Studio", CompanySimulation.Create(1000, 45), 1300);
			}
			catch (CompanySaveSlotsFullException exception)
			{
				fullSlots = exception;
			}

			Assert.That(fullSlots, Is.Not.Null);
			CompanySave firstSave = await slots.OpenSlotAsync(first.Id, 1400, confirmBackupRecovery: false);
			CompanySave secondSave = await slots.OpenSlotAsync(second.Id, 1400, confirmBackupRecovery: false);
			Assert.That((await firstSave.LoadAsync()).State.HasQaStand, Is.True);
			Assert.That((await secondSave.LoadAsync()).State.HasQaStand, Is.False);
			Assert.That((await slots.GetContinueSlotAsync()).Id, Is.EqualTo(first.Id));
		}

		private async Task VerifyBackupRecovery()
		{
			CompanySaveSlots slots = new(_directory);
			CompanySaveSlot slot = await slots.CreateSlotAsync("Recovery Studio", CompanySimulation.Create(1000, 42), 1000);
			string slotDirectory = Path.Combine(_directory, "Slots", slot.Id);
			CompanyState newer = CompanySimulation.Create(1000, 42);
			Assert.That(new CompanySimulation(newer).BuyQaStand(), Is.True);
			await new CompanySave(slotDirectory).WriteAsync(newer, 2);
			string primary = Path.Combine(slotDirectory, "company.json");
			string corruptPayload = "{ corrupted primary snapshot";
			File.WriteAllText(primary, corruptPayload);

			CompanySaveSlot listed = (await slots.ListAsync()).Single(item => item.Id == slot.Id);
			Assert.That(listed.Status, Is.EqualTo(CompanySaveSlotStatus.RecoveryAvailable));
			CompanySaveRecoveryRequiredException recoveryError = null;
			try
			{
				await slots.OpenSlotAsync(slot.Id, 2000, confirmBackupRecovery: false);
			}
			catch (CompanySaveRecoveryRequiredException exception)
			{
				recoveryError = exception;
			}

			Assert.That(recoveryError, Is.Not.Null);
			Assert.That(File.ReadAllText(primary), Is.EqualTo(corruptPayload));

			CompanySave confirmedSave = await slots.OpenSlotAsync(slot.Id, 2000, confirmBackupRecovery: true);
			Assert.That(File.ReadAllText(primary), Is.EqualTo(corruptPayload));
			using CompanySession session = new(confirmedSave, () => 1000);
			await session.OpenAsync();
			CompanyState recovered = (await new CompanySave(slotDirectory).LoadAsync()).State;
			Assert.That(recovered.HasQaStand, Is.False);
		}

		private async Task VerifyCorruptSaveIsPreserved()
		{
			CompanySaveSlots slots = new(_directory);
			CompanySaveSlot slot = await slots.CreateSlotAsync("Broken Studio", CompanySimulation.Create(1000, 42), 1000);
			string primary = Path.Combine(_directory, "Slots", slot.Id, "company.json");
			string corruptPayload = "{ irrecoverable snapshot";
			File.WriteAllText(primary, corruptPayload);

			CompanySaveSlot listed = (await slots.ListAsync()).Single(item => item.Id == slot.Id);
			Assert.That(listed.Status, Is.EqualTo(CompanySaveSlotStatus.Corrupt));
			InvalidSaveDataException loadError = null;
			try
			{
				await slots.OpenSlotAsync(slot.Id, 2000, confirmBackupRecovery: true);
			}
			catch (InvalidSaveDataException exception)
			{
				loadError = exception;
			}

			Assert.That(loadError, Is.Not.Null);
			Assert.That(File.ReadAllText(primary), Is.EqualTo(corruptPayload));
		}

		private async Task VerifyDeleteConfirmation()
		{
			CompanySaveSlots slots = new(_directory);
			CompanySaveSlot slot = await slots.CreateSlotAsync("Delete Me Studio", CompanySimulation.Create(1000, 42), 1000);
			InvalidOperationException deleteError = null;
			try
			{
				await slots.DeleteSlotAsync(slot.Id, confirmDelete: false);
			}
			catch (InvalidOperationException exception)
			{
				deleteError = exception;
			}

			Assert.That(deleteError, Is.Not.Null);
			Assert.That((await slots.ListAsync()).Single(item => item.Id == slot.Id).Status, Is.EqualTo(CompanySaveSlotStatus.Ready));

			await slots.DeleteSlotAsync(slot.Id, confirmDelete: true);
			Assert.That((await slots.ListAsync()).Single(item => item.Id == slot.Id).Status, Is.EqualTo(CompanySaveSlotStatus.Empty));
		}

		private async Task VerifyCompanyNameValidation()
		{
			CompanySaveSlots slots = new(_directory);
			CompanyState state = CompanySimulation.Create(1000, 42);
			ArgumentException invalidName = null;
			try
			{
				await slots.CreateSlotAsync(new string('A', CompanySaveSlots.MaximumNameLength + 1), state, 1000);
			}
			catch (ArgumentException exception)
			{
				invalidName = exception;
			}

			Assert.That(invalidName, Is.Not.Null);
			invalidName = null;
			try
			{
				await slots.CreateSlotAsync("Invalid\nName", state, 1000);
			}
			catch (ArgumentException exception)
			{
				invalidName = exception;
			}

			Assert.That(invalidName, Is.Not.Null);
			Assert.That((await slots.ListAsync()).All(slot => slot.Status == CompanySaveSlotStatus.Empty), Is.True);

			string maximumLengthName = new('A', CompanySaveSlots.MaximumNameLength);
			CompanySaveSlot slot = await slots.CreateSlotAsync(maximumLengthName, state, 1000);
			Assert.That(slot.Name, Is.EqualTo(maximumLengthName));
		}

		private async Task VerifyEditionIsolation()
		{
			CompanySaveSlots demoSlots = new(SteamBuildProfile.Demo.GetSaveDirectory(_directory));
			CompanySaveSlots fullSlots = new(SteamBuildProfile.Full.GetSaveDirectory(_directory));
			CompanySaveSlot demoSlot = await demoSlots.CreateSlotAsync("Demo Studio", CompanySimulation.Create(1000, 42), 1000);
			CompanySaveSlot fullSlot = await fullSlots.CreateSlotAsync("Full Studio", CompanySimulation.Create(1000, 84), 1000);

			Assert.That(demoSlot.Id, Is.EqualTo(fullSlot.Id));
			Assert.That((await demoSlots.ListAsync()).Single(slot => slot.Id == demoSlot.Id).Name, Is.EqualTo("Demo Studio"));
			Assert.That((await fullSlots.ListAsync()).Single(slot => slot.Id == fullSlot.Id).Name, Is.EqualTo("Full Studio"));
			CompanySave demoSave = await demoSlots.OpenSlotAsync(demoSlot.Id, 1100, confirmBackupRecovery: false);
			CompanySave fullSave = await fullSlots.OpenSlotAsync(fullSlot.Id, 1100, confirmBackupRecovery: false);
			Assert.That((await demoSave.LoadAsync()).State.Seed, Is.EqualTo(42));
			Assert.That((await fullSave.LoadAsync()).State.Seed, Is.EqualTo(84));
		}

		private static IEnumerator WaitFor(Task task)
		{
			while (!task.IsCompleted)
				yield return null;

			task.GetAwaiter().GetResult();
		}
	}
}