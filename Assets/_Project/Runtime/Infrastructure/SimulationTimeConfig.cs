using System;
using UnityEngine;

namespace RD.Corporation
{
	[CreateAssetMenu(menuName = "RD Corporation/Simulation Time Config", fileName = "SimulationTimeConfig")]
	public sealed class SimulationTimeConfig : ScriptableObject
	{
		private const string ResourceName = "SimulationTimeConfig";

		private CompanyBalance _balance;

		public CompanyBalance Balance => _balance ??= new CompanyBalance(ContentDefinitionsAsset.LoadRegistry());
		public int SecondsPerWeek => Balance.SecondsPerWeek;
		public int ShortForecastWeeks => Balance.ShortForecastWeeks;
		public int LongForecastWeeks => Balance.LongForecastWeeks;
		public RescueRules RescueRules => Balance.RescueRules;

		public static SimulationTimeConfig Load()
		{
			SimulationTimeConfig config = Resources.Load<SimulationTimeConfig>(ResourceName);
			if (config == null)
			{
				throw new InvalidOperationException($"The '{ResourceName}' resource is missing.");
			}

			if (config.LongForecastWeeks <= config.ShortForecastWeeks ||
				config.Balance.WeeksPerYear % config.Balance.WeeksPerMonth != 0)
			{
				throw new ContentValidationException("The balance table has invalid forecast horizons or calendar periods.");
			}

			return config;
		}
	}
}