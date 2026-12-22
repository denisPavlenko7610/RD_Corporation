using System;

namespace RD.Corporation
{
	public readonly struct GameDate
	{
		public GameDate(long year, int weekOfYear, int month, int weekOfMonth)
		{
			Year = year;
			WeekOfYear = weekOfYear;
			Month = month;
			WeekOfMonth = weekOfMonth;
		}

		public long Year { get; }

		public int WeekOfYear { get; }

		public int Month { get; }

		public int WeekOfMonth { get; }
	}

	public sealed class GameCalendar
	{
		public GameCalendar(int startYear, int weeksPerMonth, int weeksPerYear)
		{
			if (startYear < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(startYear));
			}

			if (weeksPerMonth < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(weeksPerMonth));
			}

			if (weeksPerYear < 1 || weeksPerYear % weeksPerMonth != 0)
			{
				throw new ArgumentOutOfRangeException(nameof(weeksPerYear));
			}

			StartYear = startYear;
			WeeksPerMonth = weeksPerMonth;
			WeeksPerYear = weeksPerYear;
		}

		public int StartYear { get; }

		public int WeeksPerMonth { get; }

		public int WeeksPerYear { get; }

		public GameDate GetDate(long completedWeeks)
		{
			if (completedWeeks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(completedWeeks));
			}

			long yearOffset = completedWeeks / WeeksPerYear;
			long year = checked(StartYear + yearOffset);
			int weekOfYear = (int)(completedWeeks % WeeksPerYear) + 1;
			int weekIndex = weekOfYear - 1;
			int month = weekIndex / WeeksPerMonth + 1;
			int weekOfMonth = weekIndex % WeeksPerMonth + 1;

			return new GameDate(year, weekOfYear, month, weekOfMonth);
		}
	}
}