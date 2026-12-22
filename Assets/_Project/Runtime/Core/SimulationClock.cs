using System;

namespace RD.Corporation
{
	public sealed class SimulationClock
	{
		private readonly long _simulationTicksPerWeek;

		public SimulationClock(TimeSpan durationPerWeek)
		{
			if (durationPerWeek <= TimeSpan.Zero)
			{
				throw new ArgumentOutOfRangeException(nameof(durationPerWeek));
			}

			_simulationTicksPerWeek = durationPerWeek.Ticks;
		}

		public long TotalSimulationTicks { get; private set; }

		public long CompletedWeeks => TotalSimulationTicks / _simulationTicksPerWeek;

		public long RemainderTicks => TotalSimulationTicks % _simulationTicksPerWeek;

		public long Advance(TimeSpan elapsed, int speedMultiplier = 1)
		{
			if (elapsed < TimeSpan.Zero)
			{
				throw new ArgumentOutOfRangeException(nameof(elapsed));
			}

			if (speedMultiplier < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(speedMultiplier));
			}

			long previousWeeks = CompletedWeeks;
			long addedTicks = checked(elapsed.Ticks * speedMultiplier);
			TotalSimulationTicks = checked(TotalSimulationTicks + addedTicks);

			return CompletedWeeks - previousWeeks;
		}
	}
}