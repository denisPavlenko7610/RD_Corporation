using System;

namespace RD.Corporation
{
	public sealed class SimulationRunner
	{
		private readonly SimulationControl _control;
		private readonly long _fixedStepTicks;
		private readonly int _maxCatchUpStepsPerFrame;
		private long _pendingSimulationTicks;

		public SimulationRunner(SimulationControl control, TimeSpan fixedStepDuration, int maxCatchUpStepsPerFrame)
		{
			_control = control ?? throw new ArgumentNullException(nameof(control));
			if (fixedStepDuration <= TimeSpan.Zero)
			{
				throw new ArgumentOutOfRangeException(nameof(fixedStepDuration));
			}
			if (maxCatchUpStepsPerFrame <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maxCatchUpStepsPerFrame));
			}

			FixedStepDuration = fixedStepDuration;
			_fixedStepTicks = fixedStepDuration.Ticks;
			_maxCatchUpStepsPerFrame = maxCatchUpStepsPerFrame;
		}

		public TimeSpan FixedStepDuration { get; }

		public int MaxCatchUpStepsPerFrame => _maxCatchUpStepsPerFrame;

		public TimeSpan PendingSimulationTime => TimeSpan.FromTicks(_pendingSimulationTicks);

		public int AdvanceFrame(TimeSpan elapsed)
		{
			if (elapsed < TimeSpan.Zero)
			{
				throw new ArgumentOutOfRangeException(nameof(elapsed));
			}

			int effectiveSpeedMultiplier = _control.EffectiveSpeedMultiplier;
			if (effectiveSpeedMultiplier == 0)
			{
				return 0;
			}

			long addedSimulationTicks = checked(elapsed.Ticks * effectiveSpeedMultiplier);
			long pendingSimulationTicks = checked(_pendingSimulationTicks + addedSimulationTicks);
			long availableSteps = pendingSimulationTicks / _fixedStepTicks;
			int stepsToRun = (int)Math.Min(availableSteps, _maxCatchUpStepsPerFrame);
			long processedSimulationTicks = checked((long)stepsToRun * _fixedStepTicks);

			_pendingSimulationTicks = pendingSimulationTicks - processedSimulationTicks;
			return stepsToRun;
		}
	}
}