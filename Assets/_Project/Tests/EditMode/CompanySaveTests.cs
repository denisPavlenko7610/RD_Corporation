using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RD.Save;
using UnityEngine;
using UnityEngine.TestTools;

namespace RD.Corporation.Tests
{
	public sealed class CompanySaveTests
	{
		private string _directory;

		[SetUp]
		public void CreateDirectory()
		{
			_directory = Path.Combine(Path.GetTempPath(), "RD-Corporation-Tests", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_directory);
		}

		[TearDown]
		public void DeleteDirectory() => Directory.Delete(_directory, recursive: true);

		[UnityTest]
		public IEnumerator RelaunchSettlesOfflineProgressOnlyOnce() => WaitFor(VerifyRelaunch());

		[UnityTest]
		public IEnumerator CorruptPrimaryRecoversAndPreservesTheValidBackup() => WaitFor(VerifyBackup());

		[UnityTest]
		public IEnumerator CancelledCheckpointKeepsTheLastSnapshot() => WaitFor(VerifyCancelledWrite());

		[UnityTest]
		public IEnumerator InterruptedSnapshotKeepsTheLastValidSaveAndCanRetry() => WaitFor(VerifyInterruptedWrite());

		[UnityTest]
		public IEnumerator StaleConcurrentSnapshotCannotReplaceANewerRevision() => WaitFor(VerifyStaleConcurrentWrite());

		[UnityTest]
		public IEnumerator ConcurrentCommandsCannotDuplicateAnAdvance() => WaitFor(VerifyConcurrentCommands());

		[UnityTest]
		public IEnumerator FutureSaveSchemaIsLeftIntact() => WaitFor(VerifyFutureSchema());

		[UnityTest]
		public IEnumerator SchemaOneUpgradesWithoutChangingCashOrPayingPastOrdersAgain() => WaitFor(VerifyUpgrade());

		[UnityTest]
		public IEnumerator SchemaTwoPreservesExistingOfficeAndPinsVersionOne() => WaitFor(VerifyVersionTwo());

		[UnityTest]
		public IEnumerator ConfirmedResetCannotRestoreThePreviousCompanyFromBackup() => WaitFor(VerifyReset());

		[UnityTest]
		public IEnumerator QueryProjectionIsImmutableAndChangesRevisionAfterCommands() => WaitFor(VerifyQueryProjection());

		[UnityTest]
		public IEnumerator FurniturePlacementRejectsAStalePreview() => WaitFor(VerifyStaleFurniturePlacement());

		[UnityTest]
		public IEnumerator OfficeRelocationPersistsOfficeGridAndRentAcrossReload() => WaitFor(VerifyOfficeRelocationReload());

		[UnityTest]
		public IEnumerator CandidateMarketAndDuplicateArchetypesSurviveSaveReload() => WaitFor(VerifyCandidateMarketSaveLoad());

		[UnityTest]
		public IEnumerator TrainingDurationAndSkillSurviveSaveReload() => WaitFor(VerifyTrainingSaveLoad());

		[UnityTest]
		public IEnumerator FailedRelocationSaveKeepsTheOldSnapshotAndCanRetry() => WaitFor(VerifyRelocationSaveFailure());

		[UnityTest]
		public IEnumerator StoredFurnitureAndUndoSurviveSaveReload() => WaitFor(VerifyStoredFurnitureReload());

		[UnityTest]
		public IEnumerator ReopeningSessionReplacesLoadedStateWithoutDuplicateNotifications() => WaitFor(VerifyReopenSession());

		[UnityTest]
		public IEnumerator DisposingSessionCancelsAnInFlightOpen() => WaitFor(VerifyDisposeDuringOpen());

		[UnityTest]
		public IEnumerator DisposingSessionDuringSaveKeepsTheClosedStatus() => WaitFor(VerifyDisposeDuringSave());

		[UnityTest]
		public IEnumerator AutosaveWaitsForACompletedSimulationPeriod() => WaitFor(VerifyWeeklyAutosave());

		[UnityTest]
		public IEnumerator AutosaveUsesTheGameWeekBoundary() => WaitFor(VerifyGameWeekAutosave());

		[UnityTest]
		public IEnumerator EmployeeWellbeingAndCrunchSurviveSaveReloadMidweek() => WaitFor(VerifyWellbeingSaveReload());

		[Test]
		public void RuntimeTimeForecastAndRescueRulesMatchTheBalanceTable()
		{
			string balancePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "GameData", "balance.csv"));
			string[] balanceLines = File.ReadAllLines(balancePath);
			string[] weeklyRow = balanceLines
				.Select(line => line.Split(','))
				.Single(fields => fields[0] == "seconds_per_week");
			int secondsPerWeek = int.Parse(weeklyRow[1], CultureInfo.InvariantCulture);
			int shortForecastWeeks = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "forecast_short")[1], CultureInfo.InvariantCulture);
			int longForecastWeeks = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "forecast_long")[1], CultureInfo.InvariantCulture);
			int restructuringWeeks = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "restructure_duration")[1], CultureInfo.InvariantCulture);
			int rescueCashThreshold = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "rescue_cash_threshold")[1], CultureInfo.InvariantCulture);
			int rescueReward = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "rescue_reward")[1], CultureInfo.InvariantCulture);
			int rescueCooldownWeeks = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "rescue_cooldown")[1], CultureInfo.InvariantCulture);
			int rescueMaximumPerCrisis = int.Parse(balanceLines.Select(line => line.Split(','))
				.Single(fields => fields[0] == "rescue_max_per_crisis")[1], CultureInfo.InvariantCulture);
			SimulationTimeConfig config = Resources.Load<SimulationTimeConfig>("SimulationTimeConfig");

			Assert.That(config, Is.Not.Null);
			RescueRules rescueRules = config.RescueRules;
			Assert.That(config.SecondsPerWeek, Is.EqualTo(secondsPerWeek));
			Assert.That(config.ShortForecastWeeks, Is.EqualTo(shortForecastWeeks));
			Assert.That(config.LongForecastWeeks, Is.EqualTo(longForecastWeeks));
			Assert.That(rescueRules.RestructuringSeconds, Is.EqualTo((long)restructuringWeeks * secondsPerWeek));
			Assert.That(rescueRules.CashThreshold, Is.EqualTo(rescueCashThreshold));
			Assert.That(rescueRules.Reward, Is.EqualTo(rescueReward));
			Assert.That(rescueRules.CooldownSeconds, Is.EqualTo((long)rescueCooldownWeeks * secondsPerWeek));
			Assert.That(rescueRules.MaximumPerCrisis, Is.EqualTo(rescueMaximumPerCrisis));
		}

		[UnityTest]
		public IEnumerator CompanySessionExposesFinanceForecasts() => WaitFor(VerifyCompanyFinanceForecast());

		[UnityTest]
		public IEnumerator FailedAutosaveKeepsProgressAndRetries() => WaitFor(VerifyAutosaveRetry());

		[UnityTest]
		public IEnumerator FailedCommandSaveKeepsTheActionForRetry() => WaitFor(VerifyCommandSaveRetry());

		[UnityTest]
		public IEnumerator SteamSessionDoesNotAdvanceWhileClosed() => WaitFor(VerifyActiveTimeOnly());

		[UnityTest]
		public IEnumerator SteamSessionRunnerAppliesSpeedAndIndependentPauseReasons() => WaitFor(VerifySteamRunner());

		private async Task VerifyQueryProjection()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			int notifications = 0;
			session.SnapshotChanged += _ => notifications++;
			await session.OpenAsync();
			CompanyQuerySnapshot initial = session.QuerySnapshot;
			CompanyQuerySnapshot repeated = session.QuerySnapshot;

			Assert.That(repeated.Revision, Is.EqualTo(initial.Revision));
			Assert.That(notifications, Is.EqualTo(1));
			Assert.Throws<NotSupportedException>(() => ((IList<CompanyOrderSnapshot>)initial.Orders).Clear());
			CommandResult purchase = await session.ExecuteAsync(new BuyQaStandCommand());
			if (!purchase.Succeeded)
			{
				Assert.Fail("QA purchase rejected: " + purchase.ErrorCode);
			}
			Assert.That((await new CompanySave(_directory).LoadAsync()).State.HasQaStand, Is.True);

			CompanyQuerySnapshot changed = session.QuerySnapshot;
			Assert.That(changed.Revision, Is.GreaterThan(initial.Revision));
			Assert.That(initial.HasQaStand, Is.False);
			Assert.That(changed.HasQaStand, Is.True);
			Assert.That(notifications, Is.EqualTo(2));
		}

		private async Task VerifyWeeklyAutosave()
		{
			long utc = 1000;
			CompanySession session = new(new CompanySave(_directory), () => utc);
			await session.OpenAsync(advanceOffline: false);
			string path = Path.Combine(_directory, "company.json");
			string initialPayload = File.ReadAllText(path);

			utc += CompanySimulation.PeriodSeconds - 1;
			await session.CheckpointAsync(offline: false);
			Assert.That(File.ReadAllText(path), Is.EqualTo(initialPayload));
			Assert.That(session.HasUnsavedChanges, Is.True);
			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Unsaved));
			await session.SaveNowAsync();
			CompanyState manuallySaved = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(manuallySaved.GameSeconds, Is.EqualTo(CompanySimulation.PeriodSeconds - 1));
			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Saved));

			utc++;
			await session.CheckpointAsync(offline: false);
			CompanyState saved = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(saved.GameSeconds, Is.EqualTo(CompanySimulation.PeriodSeconds));
			Assert.That(session.HasUnsavedChanges, Is.False);
			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Saved));
		}

		private async Task VerifyGameWeekAutosave()
		{
			long utc = 1000;
			CompanySession session = new(new CompanySave(_directory), () => utc, SimulationTimeConfig.Load().SecondsPerWeek);
			await session.OpenAsync(advanceOffline: false);
			string path = Path.Combine(_directory, "company.json");
			string initialPayload = File.ReadAllText(path);

			utc += 19;
			await session.CheckpointAsync(offline: false);
			Assert.That(File.ReadAllText(path), Is.EqualTo(initialPayload));

			utc++;
			await session.CheckpointAsync(offline: false);
			CompanyState saved = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(saved.GameSeconds, Is.EqualTo(20));
			Assert.That(session.HasUnsavedChanges, Is.False);
			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Saved));
		}

		private async Task VerifyAutosaveRetry()
		{
			long utc = 1000;
			CompanySession session = new(new CompanySave(_directory), () => utc);
			await session.OpenAsync(advanceOffline: false);
			utc += CompanySimulation.PeriodSeconds;
			string path = Path.Combine(_directory, "company.json");

			using (FileStream lockedPrimary = new(path, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				try
				{
					await session.CheckpointAsync(offline: false);
					Assert.Fail("A failed autosave should report the storage error.");
				}
				catch (IOException)
				{
					Assert.That(session.QuerySnapshot.GameSeconds, Is.EqualTo(CompanySimulation.PeriodSeconds));
					Assert.That(session.HasUnsavedChanges, Is.True);
					Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Failed));
				}
			}

			await session.CheckpointAsync(offline: false);
			CompanyState saved = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(saved.GameSeconds, Is.EqualTo(CompanySimulation.PeriodSeconds));
			Assert.That(session.HasUnsavedChanges, Is.False);
			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Saved));
		}

		private async Task VerifyActiveTimeOnly()
		{
			long utc = 1000;
			CompanySave initialSave = new(_directory);
			await initialSave.WriteAsync(CompanySimulation.Create(utc, 42), 1);
			utc += 3600;
			long openedAt = utc;
			CompanySession session = new(new CompanySave(_directory), () => utc, 20, useSimulationRunner: true);
			CompanyAdvanceSnapshot report = await session.OpenAsync(advanceOffline: false);
			Assert.That(report.Seconds, Is.Zero);
			Assert.That(session.QuerySnapshot.GameSeconds, Is.Zero);

			utc += 3600;
			await session.ResumeAsync();
			Assert.That(session.QuerySnapshot.GameSeconds, Is.Zero);
			Assert.That(session.QuerySnapshot.UtcSeconds, Is.EqualTo(openedAt));
			Assert.That(session.QuerySnapshot.Ledger, Is.Empty);
		}

		private async Task VerifySteamRunner()
		{
			long utc = 1000;
			using CompanySession session = new(new CompanySave(_directory), () => utc, 20, useSimulationRunner: true);
			await session.OpenAsync(advanceOffline: false);
			int stepNotifications = 0;
			session.SnapshotChanged += _ => stepNotifications++;

			Assert.That(session.UsesSimulationRunner, Is.True);
			Assert.That(session.AdvanceFrame(TimeSpan.FromMilliseconds(500)), Is.Zero);
			Assert.That(stepNotifications, Is.Zero);
			utc += 3600;
			Assert.That(session.QuerySnapshot.GameSeconds, Is.Zero);
			Assert.That(session.AdvanceFrame(TimeSpan.FromMilliseconds(500)), Is.EqualTo(1));
			Assert.That(session.QuerySnapshot.GameSeconds, Is.EqualTo(1));
			Assert.That(stepNotifications, Is.EqualTo(1));

			session.SetSpeed(4);
			Assert.That(session.AdvanceFrame(TimeSpan.FromMilliseconds(500)), Is.EqualTo(2));
			Assert.That(session.QuerySnapshot.GameSeconds, Is.EqualTo(3));
			Assert.That(stepNotifications, Is.EqualTo(3));

			session.SetPauseReason(SimulationPauseReason.Focus, paused: true);
			Assert.That(session.AdvanceFrame(TimeSpan.FromSeconds(2)), Is.Zero);
			session.SetSpeed(0);
			session.SetPauseReason(SimulationPauseReason.Focus, paused: false);
			Assert.That(session.AdvanceFrame(TimeSpan.FromSeconds(2)), Is.Zero);
			Assert.That(stepNotifications, Is.EqualTo(3));

			session.SetSpeed(2);
			Assert.That(session.AdvanceFrame(TimeSpan.FromMilliseconds(500)), Is.EqualTo(1));
			Assert.That(session.QuerySnapshot.GameSeconds, Is.EqualTo(4));
			Assert.That(stepNotifications, Is.EqualTo(4));
			await session.SaveNowAsync();
			CompanyState saved = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(saved.GameSeconds, Is.EqualTo(4));

			long relaunchedUtc = utc + 3600;
			using CompanySession relaunched = new(new CompanySave(_directory), () => relaunchedUtc, 20, useSimulationRunner: true);
			await relaunched.OpenAsync(advanceOffline: false);
			await relaunched.ResumeAsync();
			Assert.That(relaunched.QuerySnapshot.GameSeconds, Is.EqualTo(4));
		}

		private async Task VerifyCommandSaveRetry()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync(advanceOffline: false);
			string path = Path.Combine(_directory, "company.json");

			using (FileStream lockedPrimary = new(path, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				try
				{
					await session.ExecuteAsync(new BuyQaStandCommand());
					Assert.Fail("A failed command save should report the storage error.");
				}
				catch (IOException)
				{
					Assert.That(session.QuerySnapshot.HasQaStand, Is.True);
					Assert.That(session.HasUnsavedChanges, Is.True);
					Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Failed));
				}
			}

			await session.CheckpointAsync(offline: false);
			CompanyState saved = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(saved.HasQaStand, Is.True);
			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Saved));
		}

		private async Task VerifyReopenSession()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			int notifications = 0;
			session.SnapshotChanged += _ => notifications++;
			await session.OpenAsync();
			Assert.That(notifications, Is.EqualTo(1));
			Assert.That((await session.ExecuteAsync(new BuyQaStandCommand())).Succeeded, Is.True);
			int notificationsBeforeReopen = notifications;

			await session.OpenAsync();

			Assert.That(session.Ready, Is.True);
			Assert.That(session.QuerySnapshot.HasQaStand, Is.True);
			Assert.That(notifications, Is.EqualTo(notificationsBeforeReopen + 1));
			session.Dispose();
		}

		private async Task VerifyDisposeDuringOpen()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			int notifications = 0;
			session.SnapshotChanged += _ => notifications++;
			Awaitable<CompanyAdvanceSnapshot> opening = session.OpenAsync();
			session.Dispose();

			try
			{
				await opening;
				Assert.Fail("Disposing a session should cancel its pending open.");
			}
			catch (OperationCanceledException)
			{
				Assert.That(session.Ready, Is.False);
				Assert.That(notifications, Is.Zero);
				Assert.Throws<ObjectDisposedException>(() => _ = session.QuerySnapshot);
			}
		}

		private async Task VerifyDisposeDuringSave()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			session.SaveStatusChanged += status =>
			{
				if (status == CompanySaveStatus.Saving)
				{
					session.Dispose();
				}
			};

			try
			{
				await session.ExecuteAsync(new BuyQaStandCommand());
				Assert.Fail("Disposing the session should cancel the pending save.");
			}
			catch (OperationCanceledException)
			{
				Assert.That(session.Ready, Is.False);
				Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Saved));
			}
		}

		private async Task VerifyReset()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			Assert.That((await session.ExecuteAsync(new BuyQaStandCommand())).Succeeded, Is.True);
			Assert.That((await session.ExecuteAsync(new AcceptOrderCommand(1))).Succeeded, Is.True);

			string primary = Path.Combine(_directory, "company.json");
			string backup = primary + ".bak";
			Assert.That(File.Exists(backup), Is.True);
			await session.ResetAsync();

			Assert.That(session.QuerySnapshot.Cash, Is.EqualTo(6000));
			Assert.That(session.QuerySnapshot.HasQaStand, Is.False);
			Assert.That(File.Exists(backup), Is.False);
			CompanySession relaunched = new(new CompanySave(_directory), () => 1000);
			await relaunched.OpenAsync();
			Assert.That(relaunched.QuerySnapshot.Cash, Is.EqualTo(6000));
			Assert.That(relaunched.QuerySnapshot.Orders.All(order => !order.Active), Is.True);
		}

		private async Task VerifyVersionTwo()
		{
			CompanyState old = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(old);
			simulation.BuyQaStand();
			simulation.Accept(1);
			simulation.MoveFurniture(1, 2, 4, 0);
			old.Modules.Add(new ModuleState { Capability = Capability.Slots, Version = 1 });
			old.Orders[0].ReusedModules = Capability.Slots;
			old.Schema = 2;
			old.Orders[0].Pins.Clear();
			old.Modules[0].Version = 0;
			File.WriteAllText(Path.Combine(_directory, "company.json"), UnityEngine.JsonUtility.ToJson(CompanyStateDto.FromState(old)));

			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			CompanyQuerySnapshot upgraded = session.QuerySnapshot;
			Assert.That(upgraded.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(upgraded.Cash, Is.EqualTo(old.Finance.Cash));
			Assert.That(upgraded.Furniture.Single(item => item.Id == 1).X, Is.EqualTo(2));
			Assert.That(upgraded.Orders[0].Pins.Single().Version, Is.EqualTo(1));
			Assert.That(upgraded.Modules[0].Version, Is.EqualTo(1));
			Assert.That((await new CompanySave(_directory).LoadAsync()).State.Schema, Is.EqualTo(CompanySimulation.Schema));
		}

		[UnityTest]
		public IEnumerator SchemaThreeKeepsP2OperationsAndHonorsExistingOffers() => WaitFor(VerifyVersionThree());

		[UnityTest]
		public IEnumerator SchemaFourUpgradeInitializesRandomStreams() => WaitFor(VerifyVersionFour());

		[UnityTest]
		public IEnumerator ForecastDoesNotConsumeCompanyRandomStreams() => WaitFor(VerifyForecastRandomIsolation());

		[UnityTest]
		public IEnumerator RandomStreamsResumeAtTheirSavedCursors() => WaitFor(VerifyRandomStreamSaveLoad());

		[UnityTest]
		public IEnumerator SchemaFiveAssignsStableEmployeeIdsOnUpgrade() => WaitFor(VerifyEmployeeIdUpgrade());

		[UnityTest]
		public IEnumerator DuplicateEmployeeIdsAreRejected() => WaitFor(VerifyDuplicateEmployeeIds());

		[UnityTest]
		public IEnumerator BrokenEmployeeReferencesAreRejected() => WaitFor(VerifyBrokenEmployeeReferences());

		[UnityTest]
		public IEnumerator EmployeeInstanceIdsRemainMonotonicAcrossSaveLoad() => WaitFor(VerifyEmployeeIdSaveLoad());

		[UnityTest]
		public IEnumerator SameEmployeeDefinitionCanHaveDistinctInstances() => WaitFor(VerifyRepeatedEmployeeDefinition());

		[UnityTest]
		public IEnumerator SchemaSixFinanceMigratesWithoutChangingBalances() => WaitFor(VerifySchemaSixFinanceUpgrade());

		[UnityTest]
		public IEnumerator DuplicateFinanceTransactionIdsAreRejected() => WaitFor(VerifyDuplicateFinanceTransactionIds());

		[UnityTest]
		public IEnumerator InvalidFinanceSnapshotCannotBeWritten() => WaitFor(VerifyInvalidFinanceWrite());

		private async Task VerifyVersionThree()
		{
			CompanyState old = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(old);
			simulation.BuyQaStand();
			simulation.Accept(1, rush: true);
			old.Modules.Add(new ModuleState { Capability = Capability.Slots, Debt = 5, Version = 1 });
			old.Orders[0].Pins.Add(new ModulePin { Capability = Capability.Slots, Version = 1 });
			simulation.Stabilize(Capability.Slots);
			old.Notice = new OfficeEvent
			{
				Kind = OfficeEventKind.FirstRelease,
				OrderId = old.Orders[0].Id,
				ExpiresAt = old.GameSeconds + 60
			};
			old.Orders.Add(new OrderState { Id = old.NextOrderId++, TemplateId = 4 });
			int legacyOrder = old.Orders.Last().Id;
			old.Schema = 3;
			File.WriteAllText(Path.Combine(_directory, "company.json"), UnityEngine.JsonUtility.ToJson(CompanyStateDto.FromState(old)));

			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			CompanyQuerySnapshot upgraded = session.QuerySnapshot;
			Assert.That(upgraded.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(upgraded.Cash, Is.EqualTo(old.Finance.Cash));
			Assert.That(upgraded.Notice.Kind, Is.EqualTo(old.Notice.Kind));
			Assert.That(upgraded.Operations.Single().Remaining, Is.EqualTo(old.Operations.Single().Remaining));
			Assert.That(upgraded.Orders[0].Pins.Single().Version, Is.EqualTo(1));
			Assert.That(upgraded.Chapter, Is.EqualTo(CampaignChapter.Atelier));
			Assert.That(upgraded.Orders.Single(item => item.Id == legacyOrder).LegacyOffer, Is.True);
			Assert.That((await session.ExecuteAsync(new AcceptOrderCommand(legacyOrder))).Succeeded, Is.True);
		}

		private async Task VerifyVersionFour()
		{
			CompanyState old = CompanySimulation.Create(1000, 42);
			old.Schema = 4;
			old.Seed = 2718;
			old.RandomCursors = null;
			File.WriteAllText(Path.Combine(_directory, "company.json"), UnityEngine.JsonUtility.ToJson(CompanyStateDto.FromState(old)));

			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			CompanyQuerySnapshot upgraded = session.QuerySnapshot;
			CompanyState upgradedSave = (await new CompanySave(_directory).LoadAsync()).State;

			Assert.That(upgraded.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(upgradedSave.Seed, Is.EqualTo(2718));
			Assert.That(upgradedSave.RandomCursors, Is.Empty);
			Assert.That(upgradedSave.Schema, Is.EqualTo(CompanySimulation.Schema));
		}

		private async Task VerifySchemaSixFinanceUpgrade()
		{
			CompanyState old = CompanySimulation.Create(1000, 42);
			FinanceSystem.Initialize(old.Finance, 2500);
			CompanySimulation simulation = new(old);
			Assert.That(simulation.Accept(1), Is.True);
			simulation.Advance(CompanySimulation.PeriodSeconds);
			long cash = old.Finance.Cash;
			long receipts = old.Finance.Receipts;
			long payments = old.Finance.Payments;
			old.Schema = 6;
			File.WriteAllText(
				Path.Combine(_directory, "company.json"),
				UnityEngine.JsonUtility.ToJson(CompanyStateDto.FromState(old))
			);

			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync(advanceOffline: false);
			CompanyState migrated = (await new CompanySave(_directory).LoadAsync()).State;

			Assert.That(migrated.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(migrated.Finance.OpeningCash, Is.EqualTo(2500));
			Assert.That(migrated.Finance.Cash, Is.EqualTo(cash));
			Assert.That(migrated.Finance.Receipts, Is.EqualTo(receipts));
			Assert.That(migrated.Finance.Payments, Is.EqualTo(payments));
			Assert.That(FinanceSystem.IsValid(migrated.Finance), Is.True);
			Assert.That(migrated.Finance.Transactions.Select(item => item.Id).Distinct().Count(), Is.EqualTo(migrated.Finance.Transactions.Count));
			Assert.That(migrated.Finance.Transactions.Single(item => item.Reason == CashReason.Advance).ProjectId, Is.EqualTo(1));
		}

		private async Task VerifyDuplicateFinanceTransactionIds()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			Assert.That(new CompanySimulation(state).Accept(1), Is.True);
			FinanceTransaction original = state.Finance.Transactions.Single();
			state.Finance.Transactions.Add(new FinanceTransaction
			{
				Id = original.Id,
				At = original.At,
				Amount = original.Amount,
				Reason = original.Reason,
				ProjectId = original.ProjectId,
				PeriodId = original.PeriodId
			});

			await AssertInvalidState(state);
		}

		private async Task VerifyInvalidFinanceWrite()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Finance.Cash++;
			CompanySave save = new(_directory);
			bool rejected = false;
			try
			{
				await save.WriteAsync(state, 1);
			}
			catch (InvalidSaveDataException)
			{
				rejected = true;
			}

			Assert.That(rejected, Is.True);
			Assert.That(File.Exists(Path.Combine(_directory, "company.json")), Is.False);
		}

		private async Task VerifyForecastRandomIsolation()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			CompanyState beforeState = (await new CompanySave(_directory).LoadAsync()).State;
			(RandomStream Stream, long Cursor)[] cursorsBefore = beforeState.RandomCursors
				.Select(item => (item.Stream, item.Cursor)).ToArray();
			CompanyQuerySnapshot before = session.QuerySnapshot;
			CompanyForecast first = session.Forecast(1, reuse: true);
			CompanyForecast second = session.Forecast(1, reuse: true);
			CompanyQuerySnapshot after = session.QuerySnapshot;

			Assert.That(first.EarliestEtaSeconds, Is.EqualTo(second.EarliestEtaSeconds));
			Assert.That(first.LatestEtaSeconds, Is.EqualTo(second.LatestEtaSeconds));
			Assert.That(first.Scenarios.Select(item => item.Blocker), Is.EqualTo(second.Scenarios.Select(item => item.Blocker)));
			Assert.That(first.Scenarios.Select(item => item.RejectionCode), Is.EqualTo(second.Scenarios.Select(item => item.RejectionCode)));
			Assert.That(after.GameSeconds, Is.EqualTo(before.GameSeconds));
			Assert.That(after.Cash, Is.EqualTo(before.Cash));
			CompanyState afterState = (await new CompanySave(_directory).LoadAsync()).State;
			Assert.That(afterState.RandomCursors.Select(item => (item.Stream, item.Cursor)), Is.EqualTo(cursorsBefore));
		}

		private async Task VerifyCompanyFinanceForecast()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000, SimulationTimeConfig.Load().SecondsPerWeek);
			await session.OpenAsync(advanceOffline: false);

			CompanyFinanceForecast shortForecast = session.FinanceForecast(SimulationTimeConfig.Load().ShortForecastWeeks);
			CompanyFinanceForecast longForecast = session.FinanceForecast(SimulationTimeConfig.Load().LongForecastWeeks);

			Assert.That(shortForecast.HorizonWeeks, Is.EqualTo(4));
			Assert.That(shortForecast.ProjectedSettlements, Is.EqualTo(1));
			Assert.That(shortForecast.ProjectedCash, Is.EqualTo(CompanySimulation.StartingCash - 950));
			Assert.That(longForecast.HorizonWeeks, Is.EqualTo(12));
			Assert.That(longForecast.ProjectedSettlements, Is.EqualTo(3));
			Assert.That(longForecast.ProjectedCash, Is.EqualTo(CompanySimulation.StartingCash - 3 * 950));
			session.Dispose();
		}

		private async Task VerifyRandomStreamSaveLoad()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			SeededRandom.NextInt(state, RandomStream.Market, 100000);
			SeededRandom.NextInt(state, RandomStream.Events, 100000);
			CompanySave save = new(_directory);
			await save.WriteAsync(state, 1);
			(CompanyState State, bool Recovered) loaded = await save.LoadAsync();

			int expectedMarket = SeededRandom.NextInt(state, RandomStream.Market, 100000);
			int expectedPeople = SeededRandom.NextInt(state, RandomStream.People, 100000);
			int expectedEvents = SeededRandom.NextInt(state, RandomStream.Events, 100000);

			Assert.That(SeededRandom.NextInt(loaded.State, RandomStream.Market, 100000), Is.EqualTo(expectedMarket));
			Assert.That(SeededRandom.NextInt(loaded.State, RandomStream.People, 100000), Is.EqualTo(expectedPeople));
			Assert.That(SeededRandom.NextInt(loaded.State, RandomStream.Events, 100000), Is.EqualTo(expectedEvents));
			Assert.That(loaded.Recovered, Is.False);
		}

		private async Task VerifyEmployeeIdUpgrade()
		{
			CompanyState old = CompanySimulation.Create(1000, 42);
			old.Schema = 5;
			old.NextEmployeeId = 0;
			foreach (EmployeeState employee in old.Employees)
				employee.DefinitionId = 0;
			File.WriteAllText(Path.Combine(_directory, "company.json"), UnityEngine.JsonUtility.ToJson(CompanyStateDto.FromState(old)));

			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			CompanyQuerySnapshot upgraded = session.QuerySnapshot;
			CompanyState upgradedSave = (await new CompanySave(_directory).LoadAsync()).State;

			Assert.That(upgraded.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(upgraded.Employees.Select(employee => employee.DefinitionId), Is.EqualTo(new[] { 1, 2 }));
			Assert.That(upgradedSave.NextEmployeeId, Is.EqualTo(3));
		}

		private async Task VerifyDuplicateEmployeeIds()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Employees.Add(new EmployeeState { Id = 1, DefinitionId = 3, DeskId = 3 });
			state.Furniture.Add(new FurnitureState { Id = 3, Kind = FurnitureKind.Desk, X = 5, Z = 4 });
			state.NextFurnitureId = 4;
			await AssertInvalidState(state);
		}

		private async Task VerifyBrokenEmployeeReferences()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Employees[0].DeskId = 999;
			await AssertInvalidState(state);

			state.Employees[0].DeskId = 1;
			state.Employees[0].OrderId = 999;
			await AssertInvalidState(state);
		}

		private async Task VerifyEmployeeIdSaveLoad()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			CompanySimulation simulation = new(state);
			Assert.That(simulation.Build(FurnitureKind.Desk, 5, 4, 0), Is.True);
			Assert.That(simulation.Hire(3), Is.True);
			Assert.That(simulation.Dismiss(3), Is.True);

			CompanySave save = new(_directory);
			await save.WriteAsync(state, 1);
			CompanyState loaded = (await save.LoadAsync()).State;
			CompanySimulation resumed = new(loaded);
			Assert.That(resumed.Hire(3), Is.True);
			Assert.That(loaded.Employees.Single(employee => employee.DefinitionId == 3).Id, Is.EqualTo(4));
		}

		private async Task VerifyRepeatedEmployeeDefinition()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Furniture.Add(new FurnitureState { Id = 3, Kind = FurnitureKind.Desk, X = 5, Z = 4 });
			state.NextFurnitureId = 4;
			state.NextEmployeeId = 4;
			state.Employees.Add(new EmployeeState
			{
				Id = 3, DefinitionId = 2, DeskId = 3, Name = "Mina Chen", AvatarId = "avatar_2",
				TraitId = "adaptive", Role = EmployeeRole.Programmer, Skill = 1, Salary = 350
			});

			CompanySave save = new(_directory);
			await save.WriteAsync(state, 1);
			CompanyState loaded = (await save.LoadAsync()).State;

			Assert.That(loaded.Employees.Count, Is.EqualTo(3));
			Assert.That(loaded.Employees.Count(employee => employee.DefinitionId == 2), Is.EqualTo(2));
			Assert.That(loaded.Employees.Select(employee => employee.Id).Distinct().Count(), Is.EqualTo(3));
		}

		private async Task VerifyCandidateMarketSaveLoad()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			EmployeeCandidateState firstCandidate = state.Candidates[0];
			EmployeeCandidateState duplicateCandidate = new()
			{
				Id = state.NextCandidateId++,
				DefinitionId = firstCandidate.DefinitionId,
				Name = firstCandidate.Name + " Twin",
				AvatarId = firstCandidate.AvatarId,
				TraitId = firstCandidate.TraitId,
				Role = firstCandidate.Role,
				Skill = firstCandidate.Skill,
				Salary = firstCandidate.Salary,
				Fee = firstCandidate.Fee
			};
			state.Candidates.Add(duplicateCandidate);
			(int Id, int DefinitionId, string Name, string AvatarId, string TraitId, EmployeeRole Role, int Skill, int Salary, int Fee)[] expectedMarket =
				state.Candidates.Select(item => (item.Id, item.DefinitionId, item.Name, item.AvatarId, item.TraitId, item.Role, item.Skill, item.Salary, item.Fee))
				.ToArray();
			CompanySave save = new(_directory);
			await save.WriteAsync(state, 1);
			CompanyState loaded = (await save.LoadAsync()).State;

			Assert.That(loaded.Candidates.Select(item => (item.Id, item.DefinitionId, item.Name, item.AvatarId, item.TraitId, item.Role, item.Skill, item.Salary, item.Fee)),
				Is.EqualTo(expectedMarket));

			loaded.Chapter = CampaignChapter.ProductStudio;
			CompanySimulation simulation = new(loaded);
			Assert.That(simulation.Build(FurnitureKind.Desk, 5, 4, 0), Is.True);
			Assert.That(simulation.Build(FurnitureKind.Desk, 5, 2, 0), Is.True);
			EmployeeCandidateState[] sameArchetype = loaded.Candidates.Where(item =>
				item.Id == firstCandidate.Id || item.Id == duplicateCandidate.Id).ToArray();
			Assert.That(sameArchetype.Length, Is.EqualTo(2));
			foreach (EmployeeCandidateState candidate in sameArchetype)
				Assert.That(simulation.ExecuteCommand(new HireCandidateCommand(candidate.Id)).Succeeded, Is.True);

			EmployeeState[] hired = loaded.Employees.Where(item => item.DefinitionId == firstCandidate.DefinitionId).ToArray();
			Assert.That(hired.Length, Is.EqualTo(2));
			Assert.That(hired.Select(item => item.Id).Distinct().Count(), Is.EqualTo(2));
			Assert.That(hired.Select(item => item.Name).Distinct().Count(), Is.EqualTo(2));
			Assert.That(loaded.Candidates.Any(item => item.Id == firstCandidate.Id || item.Id == duplicateCandidate.Id), Is.False);

			await save.WriteAsync(loaded, 2);
			CompanyState reloaded = (await save.LoadAsync()).State;
			EmployeeState[] restoredEmployees = reloaded.Employees.Where(item => item.DefinitionId == firstCandidate.DefinitionId).ToArray();
			Assert.That(restoredEmployees.Select(item => (item.Id, item.Name, item.AvatarId, item.Role, item.Skill, item.Salary)),
				Is.EqualTo(hired.Select(item => (item.Id, item.Name, item.AvatarId, item.Role, item.Skill, item.Salary))));
			Assert.That(reloaded.Candidates.Select(item => (item.Id, item.TraitId)),
				Is.EqualTo(loaded.Candidates.Select(item => (item.Id, item.TraitId))));
		}

		private async Task VerifyTrainingSaveLoad()
		{
			CompanyState state = CompanySimulation.Create(1000, 42);
			state.Employees.Single(item => item.Id == 1).TraitId = "mentor";
			CompanySimulation simulation = new(state);
			Assert.That(simulation.ExecuteCommand(new TrainEmployeeCommand(2)).Succeeded, Is.True);
			long expectedTrainingEnd = state.Employees.Single(item => item.Id == 2).TrainingEndsAt;
			CompanySave save = new(_directory);
			await save.WriteAsync(state, 1);
			CompanyState loaded = (await save.LoadAsync()).State;
			EmployeeState worker = loaded.Employees.Single(item => item.Id == 2);
			Assert.That(worker.TrainingEndsAt, Is.EqualTo(expectedTrainingEnd));
			Assert.That(worker.MentorId, Is.EqualTo(1));

			CompanySimulation resumed = new(loaded);
			long remainingTraining = worker.TrainingEndsAt - loaded.GameSeconds;
			resumed.Advance(remainingTraining - 1);
			Assert.That(EmployeeCatalog.SkillOf(worker), Is.EqualTo(1));
			Assert.That(worker.TrainingEndsAt, Is.EqualTo(expectedTrainingEnd));
			resumed.Advance(1);
			Assert.That(EmployeeCatalog.SkillOf(worker), Is.EqualTo(2));
			Assert.That(worker.TrainingEndsAt, Is.Zero);
			Assert.That(worker.MentorId, Is.Zero);
		}

		private async Task AssertInvalidState(CompanyState state)
		{
			File.WriteAllText(Path.Combine(_directory, "company.json"), UnityEngine.JsonUtility.ToJson(CompanyStateDto.FromState(state)));
			CompanySave save = new(_directory);
			Exception error = null;
			try
			{
				await save.LoadAsync();
			}
			catch (Exception exception)
			{
				error = exception;
			}

			Assert.That(error?.GetType().Name, Is.EqualTo("InvalidSaveDataException"));
		}

		private async Task VerifyUpgrade()
		{
			string primary = Path.Combine(_directory, "company.json");
			File.WriteAllText(
				primary,
				"{\"Schema\":1,\"GameSeconds\":400,\"UtcSeconds\":1000,\"Seed\":42,\"NextOrderId\":2," +
				"\"Cash\":3650,\"Reputation\":3,\"HasQaStand\":true,\"Orders\":[{\"Id\":1,\"TemplateId\":0," +
				"\"Stage\":5,\"DueAt\":900,\"Quality\":85}],\"Ledger\":[]}"
			);

			CompanySession session = new(new CompanySave(_directory), () => 1000);
			CompanyAdvanceSnapshot report = await session.OpenAsync();
			Assert.That(report.Released, Is.Empty);
			CompanyQuerySnapshot upgraded = session.QuerySnapshot;
			Assert.That(upgraded.Schema, Is.EqualTo(CompanySimulation.Schema));
			Assert.That(upgraded.Cash, Is.EqualTo(3650));
			Assert.That(upgraded.Employees.Count, Is.EqualTo(2));
			Assert.That(upgraded.Furniture.Count, Is.EqualTo(3));
			Assert.That(upgraded.Modules.Single().Capability, Is.EqualTo(Capability.Slots));
			Assert.That(upgraded.Orders[0].Quality, Is.EqualTo(85));
			Assert.That((await new CompanySave(_directory).LoadAsync()).State.Schema, Is.EqualTo(CompanySimulation.Schema));
		}

		private async Task VerifyRelaunch()
		{
			long utc = 1000;
			CompanySession first = new(new CompanySave(_directory), () => utc);
			await first.OpenAsync();
			await first.ExecuteAsync(new BuyQaStandCommand());
			await first.ExecuteAsync(new AcceptOrderCommand(1));
			utc += 600;

			CompanySession second = new(new CompanySave(_directory), () => utc);
			CompanyAdvanceSnapshot report = await second.OpenAsync();
			Assert.That(report.Released, Is.EqualTo(new[] { 1 }));
			Assert.That(second.QuerySnapshot.Cash, Is.EqualTo(680));

			CompanySession third = new(new CompanySave(_directory), () => utc);
			Assert.That((await third.OpenAsync()).Seconds, Is.Zero);
			Assert.That(third.QuerySnapshot.Cash, Is.EqualTo(680));
			Assert.That(third.QuerySnapshot.Ledger.Count(item => item.Reason == CashReason.Release), Is.EqualTo(1));
		}

		private async Task VerifyBackup()
		{
			CompanySession first = new(new CompanySave(_directory), () => 1000);
			await first.OpenAsync();
			await first.ExecuteAsync(new BuyQaStandCommand());
			string primary = Path.Combine(_directory, "company.json");
			string backup = primary + ".bak";
			string validBackup = File.ReadAllText(backup);
			File.WriteAllText(primary, "corrupt");

			CompanySession recovered = new(new CompanySave(_directory), () => 1000);
			await recovered.OpenAsync();
			Assert.That(recovered.Recovered, Is.True);
			Assert.That(recovered.QuerySnapshot.Cash, Is.EqualTo(6000));
			Assert.That(File.ReadAllText(backup), Is.EqualTo(validBackup));
			Assert.That((await new CompanySave(_directory).LoadAsync()).Recovered, Is.False);
		}

		private async Task VerifyCancelledWrite()
		{
			long utc = 1000;
			CompanySave save = new(_directory);
			CompanySession session = new(save, () => utc);
			await session.OpenAsync();
			string primary = Path.Combine(_directory, "company.json");
			string before = File.ReadAllText(primary);
			CompanyState pending = (await save.LoadAsync()).State;
			new CompanySimulation(pending).AdvanceTo(utc + 600, offline: false);
			using CancellationTokenSource cancellation = new();
			cancellation.Cancel();
			try
			{
				await save.WriteAsync(pending, 2, cancellation.Token);
				Assert.Fail("A cancelled checkpoint should throw.");
			}
			catch (OperationCanceledException)
			{
				Assert.That(File.ReadAllText(primary), Is.EqualTo(before));
				Assert.That((await save.LoadAsync()).State.UtcSeconds, Is.EqualTo(utc));
			}
		}

		private async Task VerifyInterruptedWrite()
		{
			CompanySave save = new(_directory);
			CompanyState initial = CompanySimulation.Create(1000, 42);
			await save.WriteAsync(initial, 1);
			string primary = Path.Combine(_directory, "company.json");
			string initialPayload = File.ReadAllText(primary);
			CompanyState next = CompanySimulation.Create(1000, 42);
			Assert.That(new CompanySimulation(next).BuyQaStand(), Is.True);

			using (FileStream lockedPrimary = new(primary, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				try
				{
					await save.WriteAsync(next, 2);
					Assert.Fail("A locked primary save should prevent snapshot replacement.");
				}
				catch (IOException)
				{
				}
			}

			Assert.That(File.ReadAllText(primary), Is.EqualTo(initialPayload));
			Assert.That(Directory.GetFiles(_directory, "company.json.*.tmp"), Is.Empty);
			Assert.That((await new CompanySave(_directory).LoadAsync()).State.HasQaStand, Is.False);

			await save.WriteAsync(next, 2);
			CompanyStateDto saved = JsonUtility.FromJson<CompanyStateDto>(File.ReadAllText(primary));
			CompanyStateDto backup = JsonUtility.FromJson<CompanyStateDto>(File.ReadAllText(primary + ".bak"));
			Assert.That(saved.SnapshotRevision, Is.EqualTo(2));
			Assert.That(saved.HasQaStand, Is.True);
			Assert.That(backup.SnapshotRevision, Is.EqualTo(1));
		}

		private async Task VerifyStaleConcurrentWrite()
		{
			CompanySave save = new(_directory);
			await save.WriteAsync(CompanySimulation.Create(1000, 42), 1);
			CompanyState latest = CompanySimulation.Create(1000, 42);
			Assert.That(new CompanySimulation(latest).BuyQaStand(), Is.True);
			CompanyState stale = CompanySimulation.Create(1000, 41);
			Task latestWrite = WriteSnapshot(save, latest, 3);
			Task staleWrite = WriteSnapshot(save, stale, 2);
			await latestWrite;

			InvalidOperationException staleError = null;
			try
			{
				await staleWrite;
			}
			catch (InvalidOperationException exception)
			{
				staleError = exception;
			}

			Assert.That(staleError, Is.Not.Null);
			string primary = Path.Combine(_directory, "company.json");
			CompanyStateDto saved = JsonUtility.FromJson<CompanyStateDto>(File.ReadAllText(primary));
			CompanyStateDto backup = JsonUtility.FromJson<CompanyStateDto>(File.ReadAllText(primary + ".bak"));
			Assert.That(saved.SnapshotRevision, Is.EqualTo(3));
			Assert.That(saved.HasQaStand, Is.True);
			Assert.That(backup.SnapshotRevision, Is.EqualTo(1));
			Assert.That(backup.HasQaStand, Is.False);
		}

		private async Task VerifyOfficeRelocationReload()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			OfficeContentDefinition loft = balance.GetOffice("loft");
			OfficeGridDefinition garageGrid = new(balance.GetOffice("garage"));
			CompanyState initial = CompanySimulation.Create(1000, 42, balance);
			initial.Chapter = CampaignChapter.ProductStudio;
			initial.Reputation = loft.MinimumReputation;
			CompanySave save = new(_directory, garageGrid, balance.Content);
			await save.WriteAsync(initial, 1);

			using (CompanySession session = new(save, () => 1000, balance, false, garageGrid))
			{
				await session.OpenAsync(advanceOffline: false);
				OfficeRelocationDraft staleDraft = session.CreateOfficeRelocationDraft(loft.Id);
				Assert.That((await session.ExecuteAsync(new AcceptOrderCommand(1))).Succeeded, Is.True);

				CommandResult stale = await session.ExecuteAsync(new RelocateOfficeCommand(staleDraft));
				Assert.That(stale.Succeeded, Is.False);
				Assert.That(stale.ErrorCode, Is.EqualTo("office.stale_placement"));
				Assert.That(session.QuerySnapshot.OfficeId, Is.EqualTo("garage"));

				OfficeRelocationDraft draft = session.CreateOfficeRelocationDraft(loft.Id);
				OfficeRelocationPreview preview = session.PreviewOfficeRelocation(draft);
				long cash = session.QuerySnapshot.Cash;
				Assert.That(preview.IsValid, Is.True);

				CommandResult relocated = await session.ExecuteAsync(new RelocateOfficeCommand(draft));

				Assert.That(relocated.Succeeded, Is.True);
				Assert.That(session.QuerySnapshot.OfficeId, Is.EqualTo(loft.Id));
				Assert.That(session.QuerySnapshot.OfficeWidth, Is.EqualTo(loft.Width));
				Assert.That(session.QuerySnapshot.MonthlyRent, Is.EqualTo(loft.MonthlyCost));
				Assert.That(session.QuerySnapshot.OfficeCapacity, Is.EqualTo(loft.Capacity));
				Assert.That(session.QuerySnapshot.Cash, Is.EqualTo(cash - loft.MoveCost));
			}

			using CompanySession reopened = new(
				new CompanySave(_directory, garageGrid, balance.Content),
				() => 1000,
				balance,
				false,
				garageGrid
			);
			await reopened.OpenAsync(advanceOffline: false);
			Assert.That(reopened.QuerySnapshot.OfficeId, Is.EqualTo(loft.Id));
			Assert.That(reopened.QuerySnapshot.OfficeWidth, Is.EqualTo(loft.Width));
			Assert.That(reopened.QuerySnapshot.MonthlyRent, Is.EqualTo(loft.MonthlyCost));
			Assert.That(reopened.QuerySnapshot.Employees.Select(item => item.Id),
				Is.EqualTo(initial.Employees.Select(item => item.Id)));
		}

		private async Task VerifyRelocationSaveFailure()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			OfficeContentDefinition loft = balance.GetOffice("loft");
			OfficeGridDefinition garageGrid = new(balance.GetOffice("garage"));
			CompanyState initial = CompanySimulation.Create(1000, 42, balance);
			initial.Chapter = CampaignChapter.ProductStudio;
			initial.Reputation = loft.MinimumReputation;
			CompanySave save = new(_directory, garageGrid, balance.Content);
			await save.WriteAsync(initial, 1);
			using CompanySession session = new(save, () => 1000, balance, false, garageGrid);
			await session.OpenAsync(advanceOffline: false);
			OfficeRelocationDraft draft = session.CreateOfficeRelocationDraft(loft.Id);
			Assert.That(session.PreviewOfficeRelocation(draft).IsValid, Is.True);
			long cash = session.QuerySnapshot.Cash;
			string primary = Path.Combine(_directory, "company.json");
			string initialPayload = File.ReadAllText(primary);

			using (FileStream lockedPrimary = new(primary, FileMode.Open, FileAccess.Read, FileShare.None))
			{
				try
				{
					await session.ExecuteAsync(new RelocateOfficeCommand(draft));
					Assert.Fail("A locked save should prevent the office relocation commit.");
				}
				catch (IOException)
				{
				}
			}

			Assert.That(session.SaveStatus, Is.EqualTo(CompanySaveStatus.Failed));
			Assert.That(session.QuerySnapshot.OfficeId, Is.EqualTo("garage"));
			Assert.That(session.QuerySnapshot.Cash, Is.EqualTo(cash));
			Assert.That(File.ReadAllText(primary), Is.EqualTo(initialPayload));

			OfficeRelocationDraft retry = session.CreateOfficeRelocationDraft(loft.Id);
			Assert.That((await session.ExecuteAsync(new RelocateOfficeCommand(retry))).Succeeded, Is.True);
			Assert.That(session.QuerySnapshot.OfficeId, Is.EqualTo(loft.Id));
			Assert.That(session.QuerySnapshot.Cash, Is.EqualTo(cash - loft.MoveCost));
		}

		private static async Task WriteSnapshot(CompanySave save, CompanyState state, long revision) =>
			await save.WriteAsync(state, revision);

		private async Task VerifyConcurrentCommands()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			bool[] results = await Task.WhenAll(Accept(session), Accept(session));
			Assert.That(results.Count(result => result), Is.EqualTo(1));
			Assert.That(session.QuerySnapshot.Cash, Is.EqualTo(6400));
		}

		private async Task VerifyStaleFurniturePlacement()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			try
			{
				await session.OpenAsync();
				long cash = session.QuerySnapshot.Cash;
				FurniturePlacementPreview preview = session.PreviewFurniturePlacement(FurnitureKind.Partition, 5, 0, 0);
				Assert.That(preview.Issue, Is.EqualTo(PlacementIssue.Valid));

				CommandResult first = await session.ExecuteAsync(
					new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0, preview.Revision));
				CommandResult stale = await session.ExecuteAsync(
					new BuildFurnitureCommand(FurnitureKind.Partition, 6, 0, 0, preview.Revision));

				Assert.That(first.Succeeded, Is.True);
				Assert.That(stale.Succeeded, Is.False);
				Assert.That(stale.ErrorCode, Is.EqualTo("office.stale_placement"));
				Assert.That(session.QuerySnapshot.Cash, Is.EqualTo(cash - 100));
				Assert.That(session.QuerySnapshot.Furniture.Count(item => item.Kind == FurnitureKind.Partition), Is.EqualTo(1));
			}
			finally
			{
				session.Dispose();
			}
		}

		private async Task VerifyStoredFurnitureReload()
		{
			CompanySession session = new(new CompanySave(_directory), () => 1000);
			await session.OpenAsync();
			FurniturePlacementPreview preview = session.PreviewFurniturePlacement(FurnitureKind.Partition, 5, 0, 0);
			Assert.That((await session.ExecuteAsync(
				new BuildFurnitureCommand(FurnitureKind.Partition, 5, 0, 0, preview.Revision))).Succeeded, Is.True);
			int furnitureId = session.QuerySnapshot.Furniture.Single(item => item.Kind == FurnitureKind.Partition).Id;
			Assert.That((await session.ExecuteAsync(new StoreFurnitureCommand(furnitureId))).Succeeded, Is.True);
			session.Dispose();

			CompanySession reloaded = new(new CompanySave(_directory), () => 1000);
			try
			{
				await reloaded.OpenAsync();
				Assert.That(reloaded.QuerySnapshot.Furniture.Any(item => item.Id == furnitureId), Is.False);
				Assert.That(reloaded.QuerySnapshot.StoredFurniture.Single().Id, Is.EqualTo(furnitureId));
				Assert.That(reloaded.QuerySnapshot.CanUndoFurniture, Is.True);
				Assert.That((await reloaded.ExecuteAsync(new UndoFurnitureCommand())).Succeeded, Is.True);
				Assert.That(reloaded.QuerySnapshot.Furniture.Any(item => item.Id == furnitureId), Is.True);
				Assert.That(reloaded.QuerySnapshot.StoredFurniture, Is.Empty);
			}
			finally
			{
				reloaded.Dispose();
			}
		}

		private async Task VerifyWellbeingSaveReload()
		{
			CompanyBalance balance = SimulationTimeConfig.Load().Balance;
			CompanyState state = CompanySimulation.Create(1000, 42, balance);
			EmployeeState working = state.Employees.Single(item => item.Id == 1);
			EmployeeState resting = state.Employees.Single(item => item.Id == 2);
			CompanySimulation simulation = new(state, balance.RescueRules, balance);
			OrderState order = state.Orders.Single(item => item.Id == 1);

			Assert.That(simulation.Accept(order.Id), Is.True);
			Assert.That(simulation.Assign(working.Id, order.Id), Is.True);
			resting.Fatigue = 25;
			Assert.That(simulation.ExecuteCommand(new SetEmployeeRestingCommand(resting.Id, true)).Succeeded, Is.True);
			Assert.That(simulation.ExecuteCommand(new SetTeamCrunchCommand(true)).Succeeded, Is.True);
			simulation.Advance(5);
			Assert.That(working.WorkedThisWeek, Is.True);
			Assert.That(working.CrunchWorkedThisWeek, Is.True);

			CompanySave save = new(_directory);
			await save.WriteAsync(state, 1);
			CompanyState loaded = (await save.LoadAsync()).State;
			EmployeeState loadedWorker = loaded.Employees.Single(item => item.Id == working.Id);
			EmployeeState loadedResting = loaded.Employees.Single(item => item.Id == resting.Id);
			Assert.That(loaded.CrunchEndsAt, Is.EqualTo(2L * balance.SecondsPerWeek));
			Assert.That(loadedResting.Resting, Is.True);
			Assert.That(loadedResting.Fatigue, Is.EqualTo(25));
			Assert.That(loadedWorker.WorkedThisWeek, Is.True);
			Assert.That(loadedWorker.CrunchWorkedThisWeek, Is.True);

			CompanySimulation reloadedSimulation = new(loaded, balance.RescueRules, balance);
			reloadedSimulation.Advance(balance.SecondsPerWeek - 5);
			Assert.That(loadedWorker.Motivation, Is.EqualTo(72));
			Assert.That(loadedWorker.Fatigue, Is.EqualTo(10));
			Assert.That(loadedResting.Fatigue, Is.EqualTo(5));
			Assert.That(loadedResting.Resting, Is.True);
			Assert.That(loaded.CrunchEndsAt, Is.GreaterThan(loaded.GameSeconds));

			reloadedSimulation.Advance(balance.SecondsPerWeek);
			Assert.That(loadedWorker.Motivation, Is.EqualTo(64));
			Assert.That(loadedWorker.Fatigue, Is.EqualTo(20));
			Assert.That(loadedResting.Fatigue, Is.Zero);
			Assert.That(loadedResting.Resting, Is.False);
			Assert.That(loaded.CrunchEndsAt, Is.Zero);
		}

		private async Task VerifyFutureSchema()
		{
			string primary = Path.Combine(_directory, "company.json");
			string future = "{\"Schema\":99}";
			File.WriteAllText(primary, future);
			try
			{
				await new CompanySession(new CompanySave(_directory), () => 1000).OpenAsync();
				Assert.Fail("A future save schema should be rejected.");
			}
			catch (NotSupportedException)
			{
				Assert.That(File.ReadAllText(primary), Is.EqualTo(future));
			}
		}

		private static async Task<bool> Accept(CompanySession session) =>
			(await session.ExecuteAsync(new AcceptOrderCommand(1))).Succeeded;

		private static IEnumerator WaitFor(Task task)
		{
			while (!task.IsCompleted)
				yield return null;

			task.GetAwaiter().GetResult();
		}
	}
}