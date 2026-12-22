using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RD.Corporation
{
	public sealed class BalanceCatalog
	{
		private readonly IReadOnlyDictionary<string, BalanceContentDefinition> _valuesById;

		public BalanceCatalog(IEnumerable<BalanceContentDefinition> values)
		{
			if (values == null)
			{
				throw new ContentValidationException("The 'balance' content table is missing.");
			}

			Dictionary<string, BalanceContentDefinition> valuesById = new(StringComparer.Ordinal);
			foreach (BalanceContentDefinition value in values)
			{
				if (value == null || string.IsNullOrWhiteSpace(value.Id) || string.IsNullOrWhiteSpace(value.Unit))
				{
					throw new ContentValidationException("The balance table contains a record with a missing ID or unit.");
				}

				if (!valuesById.TryAdd(value.Id, value))
				{
					throw new ContentValidationException($"The balance table has duplicate ID '{value.Id}'.");
				}
			}

			_valuesById = new ReadOnlyDictionary<string, BalanceContentDefinition>(valuesById);
		}

		public bool TryGet(string id, out BalanceContentDefinition definition) => _valuesById.TryGetValue(id, out definition);

		public long GetValue(string id, string expectedUnit)
		{
			if (!_valuesById.TryGetValue(id, out BalanceContentDefinition definition))
			{
				throw new ContentValidationException($"The balance table is missing required ID '{id}'.");
			}

			if (!string.Equals(definition.Unit, expectedUnit, StringComparison.Ordinal))
			{
				throw new ContentValidationException($"Balance ID '{id}' must use unit '{expectedUnit}', not '{definition.Unit}'.");
			}

			return definition.Value;
		}

		public int GetInt32(string id, string expectedUnit)
		{
			long value = GetValue(id, expectedUnit);
			if (value < int.MinValue || value > int.MaxValue)
			{
				throw new ContentValidationException($"Balance ID '{id}' is outside the supported integer range.");
			}

			return (int)value;
		}
	}

	public sealed class CompanyBalance
	{
		private static readonly IReadOnlyDictionary<FurnitureKind, string> FurnitureDefinitionIds =
			new ReadOnlyDictionary<FurnitureKind, string>(new Dictionary<FurnitureKind, string>
			{
				[FurnitureKind.Desk] = "desk",
				[FurnitureKind.QaStand] = "qa_stand",
				[FurnitureKind.MeetingTable] = "meeting_table",
				[FurnitureKind.Kitchen] = "kitchen",
				[FurnitureKind.SupportDesk] = "support",
				[FurnitureKind.Partition] = "partition",
				[FurnitureKind.PlanningBoard] = "planning_board",
				[FurnitureKind.QuietBooth] = "quiet_booth",
				[FurnitureKind.AutomationRack] = "rack",
				[FurnitureKind.Archive] = "shelf",
				[FurnitureKind.ClientCounter] = "reception",
				[FurnitureKind.DevWorkstation] = "dev_workstation",
				[FurnitureKind.Sofa] = "sofa",
				[FurnitureKind.Plant] = "plant",
				[FurnitureKind.TrainingStation] = "training"
			});
		private readonly ContentRegistry _content;
		private readonly BalanceCatalog _balance;

		public CompanyBalance(ContentRegistry content)
		{
			_content = content ?? throw new ArgumentNullException(nameof(content));
			_balance = new BalanceCatalog(content.Balance);
		}

		public int SecondsPerWeek => PositiveInt("seconds_per_week", "seconds");
		public int WeeksPerMonth => PositiveInt("weeks_per_month", "weeks");
		public int WeeksPerYear => PositiveInt("weeks_per_year", "weeks");
		public int StartYear => PositiveInt("start_year", "year");
		public int StartingCash => NonNegativeInt("start_cash", "credits");
		public int StartingEmployeeSalary => NonNegativeInt("start_employee_salary", "credits/month");
		public int MaximumSpeed => PositiveInt("max_speed", "multiplier");
		public int BaseWorkPerWeek => PositiveInt("base_work_per_week", "WU/week");
		public int ShortForecastWeeks => PositiveInt("forecast_short", "weeks");
		public int LongForecastWeeks => PositiveInt("forecast_long", "weeks");
		public GameCalendar Calendar => new(StartYear, WeeksPerMonth, WeeksPerYear);

		public int SettlementPeriodSeconds => checked(SecondsPerWeek * WeeksPerMonth);
		public int DebtRepaymentBasisPoints => BasisPoints("debt_repay");
		public int ContractAdvanceBasisPoints => BasisPoints("contract_advance");
		public int ContractLatePenaltyBasisPoints => BasisPoints("contract_late_penalty");
		public int FurnitureResaleBasisPoints => BasisPoints("furniture_resale");
		public int MentorTrainingSpeedBasisPoints => BasisPoints("mentor_training_speed");
		public int MentorCapacityCostBasisPoints => _balance.TryGet("mentor_capacity_cost", out _)
			? BasisPoints("mentor_capacity_cost")
			: 2000;
		public int StartingMotivation => Points("starting_motivation");
		public int StartingFatigue => Points("starting_fatigue");
		public int FatigueWorkGain => PointRate("fatigue_work_gain");
		public int FatigueRestRecovery => PointRate("fatigue_rest_recovery");
		public int MotivationCrunchLoss => PointRate("motivation_crunch_loss");
		public int CrunchMaximumWeeks => PositiveInt("crunch_max_weeks", "weeks");
		public int CrunchRateBasisPoints => RateBasisPoints("crunch_rate_bonus");
		public int MotivationFactorMinimumBasisPoints => RateBasisPoints("motivation_factor_min");
		public int MotivationFactorMaximumBasisPoints => RateBasisPoints("motivation_factor_max");
		public int FatigueFactorMinimumBasisPoints => RateBasisPoints("fatigue_factor_min");
		public int FatigueFactorMaximumBasisPoints => RateBasisPoints("fatigue_factor_max");
		public int MotivationFactorBasisPoints(int motivation)
		{
			int minimum = MotivationFactorMinimumBasisPoints;
			int maximum = MotivationFactorMaximumBasisPoints;
			if (minimum > maximum)
			{
				throw new ContentValidationException("Motivation factor minimum cannot exceed its maximum.");
			}

			return minimum + (int)((long)(maximum - minimum) * Math.Clamp(motivation, 0, 100) / 100);
		}

		public int FatigueFactorBasisPoints(int fatigue)
		{
			int minimum = FatigueFactorMinimumBasisPoints;
			int maximum = FatigueFactorMaximumBasisPoints;
			if (minimum > maximum)
			{
				throw new ContentValidationException("Fatigue factor minimum cannot exceed its maximum.");
			}

			return maximum - (int)((long)(maximum - minimum) * Math.Clamp(fatigue, 0, 100) / 100);
		}

		public int ExpansionCost => PositiveInt("office_expansion_cost", "credits");
		public int ExpansionReputationRequired => NonNegativeInt("office_expansion_reputation", "points");
		public int MonthlyRent => GetOffice("garage").MonthlyCost;
		public ContentRegistry Content => _content;
		public RescueRules RescueRules => new(
			PositiveInt("restructure_duration", "weeks"),
			NonNegativeInt("rescue_cash_threshold", "credits"),
			PositiveInt("rescue_reward", "credits"),
			NonNegativeInt("rescue_cooldown", "weeks"),
			PositiveInt("rescue_max_per_crisis", "count"),
			SecondsPerWeek
		);

		public FurnitureContentDefinition GetFurniture(string id)
		{
			if (!_content.TryGetFurniture(id, out FurnitureContentDefinition definition))
			{
				throw new ContentValidationException($"The furniture table is missing required ID '{id}'.");
			}

			return definition;
		}

		public bool TryGetFurniture(FurnitureKind kind, out FurnitureContentDefinition definition)
		{
			definition = null;
			return TryGetFurnitureDefinitionId(kind, out string id) && _content.TryGetFurniture(id, out definition);
		}

		public static bool TryGetFurnitureDefinitionId(FurnitureKind kind, out string id) =>
			FurnitureDefinitionIds.TryGetValue(kind, out id);

		public string FurnitureId(FurnitureKind kind) => TryGetFurniture(kind, out FurnitureContentDefinition definition)
			? definition.Id
			: null;

		public OfficeContentDefinition GetOffice(string id)
		{
			if (!_content.TryGetOffice(id, out OfficeContentDefinition definition))
			{
				throw new ContentValidationException($"The offices table is missing required ID '{id}'.");
			}

			return definition;
		}

		public IReadOnlyList<int> SpeedMultipliers
		{
			get
			{
				int maximumSpeed = MaximumSpeed;
				List<int> speeds = new() { 1 };
				for (int speed = 2; speed < maximumSpeed;)
				{
					speeds.Add(speed);
					if (speed > maximumSpeed / 2)
					{
						break;
					}

					speed *= 2;
				}

				if (speeds[speeds.Count - 1] != maximumSpeed)
				{
					speeds.Add(maximumSpeed);
				}

				return Array.AsReadOnly(speeds.ToArray());
			}
		}

		public int GetInt32(string id, string expectedUnit) => _balance.GetInt32(id, expectedUnit);

		private int PositiveInt(string id, string unit)
		{
			int value = _balance.GetInt32(id, unit);
			if (value <= 0)
			{
				throw new ContentValidationException($"Balance ID '{id}' must be greater than zero.");
			}

			return value;
		}

		private int NonNegativeInt(string id, string unit)
		{
			int value = _balance.GetInt32(id, unit);
			if (value < 0)
			{
				throw new ContentValidationException($"Balance ID '{id}' cannot be negative.");
			}

			return value;
		}

		private int BasisPoints(string id)
		{
			int value = _balance.GetInt32(id, "bp");
			if (value < 0 || value > 10000)
			{
				throw new ContentValidationException($"Balance ID '{id}' must be between 0 and 10000 basis points.");
			}

			return value;
		}

		private int Points(string id)
		{
			int value = _balance.GetInt32(id, "points");
			if (value < 0 || value > 100)
			{
				throw new ContentValidationException($"Balance ID '{id}' must be between 0 and 100 points.");
			}

			return value;
		}

		private int PointRate(string id)
		{
			int value = _balance.GetInt32(id, "points/week");
			if (value < 0 || value > 100)
			{
				throw new ContentValidationException($"Balance ID '{id}' must be between 0 and 100 points per week.");
			}

			return value;
		}

		private int RateBasisPoints(string id)
		{
			int value = _balance.GetInt32(id, "bp");
			if (value < 0 || value > 20000)
			{
				throw new ContentValidationException($"Balance ID '{id}' must be between 0 and 20000 basis points.");
			}

			return value;
		}
	}
}