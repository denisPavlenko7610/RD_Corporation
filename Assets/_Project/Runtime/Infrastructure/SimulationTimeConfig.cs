using System;
using UnityEngine;

namespace RD.Corporation
{
	[CreateAssetMenu(menuName = "RD Corporation/Simulation Time Config", fileName = "SimulationTimeConfig")]
	public sealed class SimulationTimeConfig : ScriptableObject
	{
		private const string ResourceName = "SimulationTimeConfig";

		[SerializeField, Min(1)] private int _secondsPerWeek;

		public int SecondsPerWeek => _secondsPerWeek;

		public static SimulationTimeConfig Load()
		{
			SimulationTimeConfig config = Resources.Load<SimulationTimeConfig>(ResourceName);
			if (config == null)
				throw new InvalidOperationException($"The '{ResourceName}' resource is missing.");

			if (config._secondsPerWeek <= 0)
				throw new InvalidOperationException("The configured simulation week must be positive.");

			return config;
		}
	}
}