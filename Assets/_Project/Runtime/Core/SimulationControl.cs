using System;
using System.Collections.Generic;

namespace RD.Corporation
{
	[Flags]
	public enum SimulationPauseReason
	{
		None = 0,
		User = 1,
		Menu = 2,
		Event = 4,
		Focus = 8
	}

	public sealed class SimulationControl
	{
		private readonly HashSet<int> _supportedSpeedMultipliers;
		private int _selectedSpeedMultiplier = 1;
		private SimulationPauseReason _pauseReasons;
		private bool _stopped;

		public SimulationControl(IEnumerable<int> supportedSpeedMultipliers)
		{
			if (supportedSpeedMultipliers == null)
			{
				throw new ArgumentNullException(nameof(supportedSpeedMultipliers));
			}

			_supportedSpeedMultipliers = new HashSet<int>();
			foreach (int speedMultiplier in supportedSpeedMultipliers)
			{
				if (speedMultiplier <= 0)
				{
					throw new ArgumentOutOfRangeException(nameof(supportedSpeedMultipliers));
				}

				_supportedSpeedMultipliers.Add(speedMultiplier);
			}

			if (!_supportedSpeedMultipliers.Contains(1))
			{
				throw new ArgumentException("Supported speeds must include 1.", nameof(supportedSpeedMultipliers));
			}
		}

		public int SelectedSpeedMultiplier => _selectedSpeedMultiplier;

		public int EffectiveSpeedMultiplier => IsPaused ? 0 : _selectedSpeedMultiplier;

		public SimulationPauseReason PauseReasons => _pauseReasons;

		public bool IsPaused => _stopped || _pauseReasons != SimulationPauseReason.None;

		public bool IsStopped => _stopped;

		public void SetSpeed(int speedMultiplier)
		{
			if (speedMultiplier == 0)
			{
				AddPauseReason(SimulationPauseReason.User);
				return;
			}

			if (!_supportedSpeedMultipliers.Contains(speedMultiplier))
			{
				throw new ArgumentOutOfRangeException(nameof(speedMultiplier));
			}

			_selectedSpeedMultiplier = speedMultiplier;
			RemovePauseReason(SimulationPauseReason.User);
		}

		public bool AddPauseReason(SimulationPauseReason reason)
		{
			ValidatePauseReason(reason);

			if ((_pauseReasons & reason) == reason)
			{
				return false;
			}

			_pauseReasons |= reason;
			return true;
		}

		public bool RemovePauseReason(SimulationPauseReason reason)
		{
			ValidatePauseReason(reason);

			if ((_pauseReasons & reason) == 0)
			{
				return false;
			}

			_pauseReasons &= ~reason;
			return true;
		}

		public void Stop()
		{
			_stopped = true;
		}

		public long Advance(SimulationClock clock, TimeSpan elapsed)
		{
			if (clock == null)
			{
				throw new ArgumentNullException(nameof(clock));
			}

			return clock.Advance(elapsed, EffectiveSpeedMultiplier);
		}

		private static void ValidatePauseReason(SimulationPauseReason reason)
		{
			if (reason != SimulationPauseReason.User &&
				reason != SimulationPauseReason.Menu &&
				reason != SimulationPauseReason.Event &&
				reason != SimulationPauseReason.Focus)
			{
				throw new ArgumentOutOfRangeException(nameof(reason));
			}
		}
	}
}