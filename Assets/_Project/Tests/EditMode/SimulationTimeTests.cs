using System;
using NUnit.Framework;

namespace RD.Corporation.Tests
{
	public sealed class SimulationTimeTests
	{
		[Test]
		public void ClockProducesTheSameWeekForDifferentFrameChunks()
		{
			TimeSpan weekDuration = TimeSpan.FromSeconds(20);
			SimulationClock singleFrame = new(weekDuration);
			SimulationClock multipleFrames = new(weekDuration);

			Assert.That(singleFrame.Advance(weekDuration), Is.EqualTo(1));

			long completedWeeks = 0;
			for (int frame = 0; frame < 200; frame++)
				completedWeeks += multipleFrames.Advance(TimeSpan.FromMilliseconds(100));

			Assert.That(completedWeeks, Is.EqualTo(singleFrame.CompletedWeeks));
			Assert.That(multipleFrames.TotalSimulationTicks, Is.EqualTo(singleFrame.TotalSimulationTicks));
			Assert.That(multipleFrames.RemainderTicks, Is.Zero);
		}

		[Test]
		public void ClockPreservesFractionalWeeksAndDoesNotAdvanceWhilePaused()
		{
			SimulationClock clock = new(TimeSpan.FromSeconds(20));

			Assert.That(clock.Advance(TimeSpan.FromSeconds(10)), Is.Zero);
			Assert.That(clock.Advance(TimeSpan.FromSeconds(5), speedMultiplier: 0), Is.Zero);
			Assert.That(clock.Advance(TimeSpan.FromSeconds(10)), Is.EqualTo(1));
			Assert.That(clock.CompletedWeeks, Is.EqualTo(1));
		}

		[Test]
		public void ClockRejectsNegativeElapsedTimeAndSpeed()
		{
			SimulationClock clock = new(TimeSpan.FromSeconds(20));

			Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(TimeSpan.FromSeconds(-1)));
			Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(TimeSpan.FromSeconds(1), speedMultiplier: -1));
		}

		[TestCase(1)]
		[TestCase(2)]
		[TestCase(4)]
		public void SimulationControlAdvancesAtSelectedSpeed(int speedMultiplier)
		{
			SimulationClock clock = new(TimeSpan.FromSeconds(20));
			SimulationControl control = new(new[] { 1, 2, 4 });
			control.SetSpeed(speedMultiplier);

			control.Advance(clock, TimeSpan.FromSeconds(5));

			Assert.That(clock.TotalSimulationTicks, Is.EqualTo(TimeSpan.FromSeconds(5 * speedMultiplier).Ticks));
		}

		[Test]
		public void PauseReasonsRemainIndependentAndSpeedCanBeChangedWhilePaused()
		{
			SimulationControl control = new(new[] { 1, 2, 4 });
			control.SetSpeed(0);
			control.AddPauseReason(SimulationPauseReason.Menu);
			control.AddPauseReason(SimulationPauseReason.Event);

			control.SetSpeed(4);
			control.RemovePauseReason(SimulationPauseReason.Event);

			Assert.That(control.IsPaused, Is.True);
			Assert.That(control.EffectiveSpeedMultiplier, Is.Zero);
			Assert.That(control.SelectedSpeedMultiplier, Is.EqualTo(4));

			control.RemovePauseReason(SimulationPauseReason.Menu);

			Assert.That(control.IsPaused, Is.False);
			Assert.That(control.EffectiveSpeedMultiplier, Is.EqualTo(4));
		}

		[Test]
		public void FocusLossAndStopDoNotAccumulateElapsedTime()
		{
			SimulationClock clock = new(TimeSpan.FromSeconds(20));
			SimulationControl control = new(new[] { 1, 2, 4 });
			control.SetSpeed(2);
			control.AddPauseReason(SimulationPauseReason.Focus);

			control.Advance(clock, TimeSpan.FromHours(1));
			Assert.That(clock.TotalSimulationTicks, Is.Zero);

			control.RemovePauseReason(SimulationPauseReason.Focus);
			control.Advance(clock, TimeSpan.FromSeconds(1));
			control.Stop();
			control.Advance(clock, TimeSpan.FromHours(1));

			Assert.That(control.IsStopped, Is.True);
			Assert.That(clock.TotalSimulationTicks, Is.EqualTo(TimeSpan.FromSeconds(2).Ticks));
		}

		[Test]
		public void SimulationControlRejectsUnsupportedSpeedAndPauseReason()
		{
			SimulationControl control = new(new[] { 1, 2, 4 });

			Assert.Throws<ArgumentOutOfRangeException>(() => control.SetSpeed(3));
			Assert.Throws<ArgumentOutOfRangeException>(() => control.AddPauseReason(SimulationPauseReason.None));
			Assert.Throws<ArgumentOutOfRangeException>(() => control.RemovePauseReason((SimulationPauseReason)16));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationControl(new[] { 0, 1 }));
			Assert.Throws<ArgumentException>(() => new SimulationControl(new[] { 2, 4 }));
		}

		[Test]
		public void RunnerLimitsCatchUpAndRetainsUnprocessedTime()
		{
			SimulationControl control = new(new[] { 1, 2, 4 });
			SimulationRunner runner = new(control, TimeSpan.FromMilliseconds(1), maxCatchUpStepsPerFrame: 3);

			int firstFrameSteps = runner.AdvanceFrame(TimeSpan.FromSeconds(10));
			int secondFrameSteps = runner.AdvanceFrame(TimeSpan.Zero);

			Assert.That(firstFrameSteps, Is.EqualTo(3));
			Assert.That(secondFrameSteps, Is.EqualTo(3));
			Assert.That(firstFrameSteps, Is.LessThanOrEqualTo(runner.MaxCatchUpStepsPerFrame));
			Assert.That(runner.PendingSimulationTime, Is.EqualTo(TimeSpan.FromSeconds(9.994)));
		}

		[Test]
		public void RunnerProducesSameStateHashForEquivalentFrameDeltasAndSpeeds()
		{
			ulong speedOneHash = RunSimulationAndGetStateHash(1, new[] { 100, 250, 150, 500, 300, 700 });
			ulong speedTwoHash = RunSimulationAndGetStateHash(2, new[] { 50, 125, 75, 250, 150, 350 });
			ulong speedFourHash = RunSimulationAndGetStateHash(4, new[] { 25, 50, 75, 100, 125, 125 });

			Assert.That(speedTwoHash, Is.EqualTo(speedOneHash));
			Assert.That(speedFourHash, Is.EqualTo(speedOneHash));
		}

		[Test]
		public void RunnerDoesNotAccumulateTimeWhilePausedAndRetainsPendingSteps()
		{
			SimulationControl control = new(new[] { 1, 2, 4 });
			SimulationRunner runner = new(control, TimeSpan.FromMilliseconds(100), maxCatchUpStepsPerFrame: 2);
			int initialSteps = runner.AdvanceFrame(TimeSpan.FromMilliseconds(350));
			control.AddPauseReason(SimulationPauseReason.Focus);

			int pausedSteps = runner.AdvanceFrame(TimeSpan.FromMilliseconds(500));
			TimeSpan pendingWhilePaused = runner.PendingSimulationTime;
			control.RemovePauseReason(SimulationPauseReason.Focus);
			int resumedSteps = runner.AdvanceFrame(TimeSpan.Zero);
			int finalSteps = runner.AdvanceFrame(TimeSpan.FromMilliseconds(50));

			Assert.That(initialSteps, Is.EqualTo(2));
			Assert.That(pausedSteps, Is.Zero);
			Assert.That(pendingWhilePaused, Is.EqualTo(TimeSpan.FromMilliseconds(150)));
			Assert.That(resumedSteps, Is.EqualTo(1));
			Assert.That(finalSteps, Is.EqualTo(1));
			Assert.That(runner.PendingSimulationTime, Is.EqualTo(TimeSpan.Zero));
		}

		[Test]
		public void RunnerRejectsInvalidConfigurationElapsedTimeAndOverflow()
		{
			SimulationControl control = new(new[] { 1, 2, 4 });
			Assert.Throws<ArgumentNullException>(() => new SimulationRunner(null, TimeSpan.FromMilliseconds(1), 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationRunner(control, TimeSpan.Zero, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationRunner(control, TimeSpan.FromMilliseconds(1), 0));

			SimulationRunner runner = new(control, TimeSpan.FromMilliseconds(1), 1);
			Assert.Throws<ArgumentOutOfRangeException>(() => runner.AdvanceFrame(TimeSpan.FromTicks(-1)));

			control.SetSpeed(4);
			Assert.Throws<OverflowException>(() => runner.AdvanceFrame(TimeSpan.MaxValue));
			Assert.That(runner.PendingSimulationTime, Is.EqualTo(TimeSpan.Zero));
		}

		[Test]
		public void CalendarMapsFourWeekMonthsAndFortyEightWeekYears()
		{
			GameCalendar calendar = new(startYear: 2015, weeksPerMonth: 4, weeksPerYear: 48);

			AssertDate(calendar.GetDate(0), 2015, 1, 1, 1);
			AssertDate(calendar.GetDate(3), 2015, 4, 1, 4);
			AssertDate(calendar.GetDate(4), 2015, 5, 2, 1);
			AssertDate(calendar.GetDate(47), 2015, 48, 12, 4);
			AssertDate(calendar.GetDate(48), 2016, 1, 1, 1);
			AssertDate(calendar.GetDate(3 * 48 + 47), 2018, 48, 12, 4);
		}

		[Test]
		public void CalendarRejectsInvalidConfigurationAndNegativeWeeks()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar(0, 4, 48));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar(2015, 0, 48));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar(2015, 5, 48));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar(2015, 4, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar(2015, 4, 48).GetDate(-1));
		}

		private static void AssertDate(GameDate date, long year, int weekOfYear, int month, int weekOfMonth)
		{
			Assert.That(date.Year, Is.EqualTo(year));
			Assert.That(date.WeekOfYear, Is.EqualTo(weekOfYear));
			Assert.That(date.Month, Is.EqualTo(month));
			Assert.That(date.WeekOfMonth, Is.EqualTo(weekOfMonth));
		}

		private static ulong RunSimulationAndGetStateHash(int speedMultiplier, int[] frameDurationsMilliseconds)
		{
			SimulationControl control = new(new[] { 1, 2, 4 });
			control.SetSpeed(speedMultiplier);
			SimulationRunner runner = new(control, TimeSpan.FromMilliseconds(20), maxCatchUpStepsPerFrame: 256);
			ulong stateHash = 14695981039346656037UL;
			long simulationState = 0;

			foreach (int frameDurationMilliseconds in frameDurationsMilliseconds)
			{
				int steps = runner.AdvanceFrame(TimeSpan.FromMilliseconds(frameDurationMilliseconds));
				for (int step = 0; step < steps; step++)
				{
					simulationState = checked(simulationState + runner.FixedStepDuration.Ticks);
					stateHash = unchecked((stateHash ^ (ulong)simulationState) * 1099511628211UL);
				}
			}

			Assert.That(simulationState, Is.EqualTo(TimeSpan.FromSeconds(2).Ticks));
			Assert.That(runner.PendingSimulationTime, Is.EqualTo(TimeSpan.Zero));
			return stateHash;
		}
	}
}