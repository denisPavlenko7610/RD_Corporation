using System;
using System.Collections.Generic;

namespace RD.Corporation
{
	public sealed class CompanyFinanceForecast
	{
		internal CompanyFinanceForecast(
			int horizonWeeks,
			long horizonSeconds,
			long currentCash,
			long currentDebt,
			long actualOperatingProfit,
			bool hasActualOperatingPeriod,
			long monthlySubscriptionIncome,
			long monthlyPayroll,
			long monthlyRent,
			long projectedMonthlyOperatingProfit,
			int projectedSettlements,
			long projectedReceipts,
			long projectedExpenses,
			long projectedDebtPayments,
			long projectedCash,
			long projectedDebt,
			long? cashRunwaySeconds,
			int pausedSubscriptions
		)
		{
			HorizonWeeks = horizonWeeks;
			HorizonSeconds = horizonSeconds;
			CurrentCash = currentCash;
			CurrentDebt = currentDebt;
			ActualOperatingProfit = actualOperatingProfit;
			HasActualOperatingPeriod = hasActualOperatingPeriod;
			MonthlySubscriptionIncome = monthlySubscriptionIncome;
			MonthlyPayroll = monthlyPayroll;
			MonthlyRent = monthlyRent;
			ProjectedMonthlyOperatingProfit = projectedMonthlyOperatingProfit;
			OperatingProfitVariance = hasActualOperatingPeriod
				? checked(actualOperatingProfit - projectedMonthlyOperatingProfit)
				: null;
			ProjectedSettlements = projectedSettlements;
			ProjectedReceipts = projectedReceipts;
			ProjectedExpenses = projectedExpenses;
			ProjectedDebtPayments = projectedDebtPayments;
			ProjectedCash = projectedCash;
			ProjectedDebt = projectedDebt;
			CashRunwaySeconds = cashRunwaySeconds;
			PausedSubscriptions = pausedSubscriptions;
		}

		public int HorizonWeeks { get; }
		public long HorizonSeconds { get; }
		public long CurrentCash { get; }
		public long CurrentDebt { get; }
		public long ActualOperatingProfit { get; }
		public bool HasActualOperatingPeriod { get; }
		public long MonthlySubscriptionIncome { get; }
		public long MonthlyPayroll { get; }
		public long MonthlyRent { get; }
		public long ProjectedMonthlyOperatingProfit { get; }
		public long? OperatingProfitVariance { get; }
		public int ProjectedSettlements { get; }
		public long ProjectedReceipts { get; }
		public long ProjectedExpenses { get; }
		public long ProjectedDebtPayments { get; }
		public long ProjectedCash { get; }
		public long ProjectedDebt { get; }
		public long? CashRunwaySeconds { get; }
		public bool RunwayBeyondHorizon => CurrentCash > 0 && !CashRunwaySeconds.HasValue;
		public int PausedSubscriptions { get; }
		public IReadOnlyList<string> Assumptions { get; } = Array.AsReadOnly(new[]
		{
			"currentStaffAndRent",
			"activeSubscriptionsAssumeSupportContinues",
			"futureSalesAndContractsExcluded",
			"futureEventsAndCommandsExcluded",
			"monthlySettlementBoundaries"
		});
	}

	public static class CompanyFinanceForecaster
	{
		public static CompanyFinanceForecast Estimate(
			CompanyState state,
			int horizonWeeks,
			int secondsPerWeek,
			int maximumHorizonWeeks,
			CompanyBalance balance = null
		)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (maximumHorizonWeeks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maximumHorizonWeeks));
			}
			if (horizonWeeks <= 0 || horizonWeeks > maximumHorizonWeeks)
			{
				throw new ArgumentOutOfRangeException(nameof(horizonWeeks));
			}
			if (secondsPerWeek <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(secondsPerWeek));
			}
			if (state.GameSeconds < 0 || !FinanceSystem.IsValid(state.Finance) || state.Employees == null ||
				state.Orders == null || state.Modules == null || state.Operations == null)
			{
				throw new InvalidOperationException("The company state is invalid for a finance forecast.");
			}

			secondsPerWeek = balance?.SecondsPerWeek ?? secondsPerWeek;
			int periodSeconds = balance?.SettlementPeriodSeconds ?? CompanySimulation.PeriodSeconds;
			int debtRepaymentBasisPoints = balance?.DebtRepaymentBasisPoints ?? 2500;
			long horizonSeconds = checked((long)horizonWeeks * secondsPerWeek);
			long horizonEnd = checked(state.GameSeconds + horizonSeconds);
			CompanySimulation simulation = new(state, RescueRules.Disabled, balance);
			long monthlyPayroll = 0;
			foreach (EmployeeState employee in state.Employees)
			{
				if (employee == null || !EmployeeCatalog.IsKnown(employee.DefinitionId))
				{
					throw new InvalidOperationException("The employee roster is invalid for a finance forecast.");
				}

				monthlyPayroll = checked(monthlyPayroll + simulation.MonthlySalary(employee));
			}

			List<long> monthlyReceipts = new();
			long monthlySubscriptionIncome = 0;
			int pausedSubscriptions = 0;
			foreach (OrderState order in state.Orders)
			{
				if (order == null || !OrderCatalog.IsKnown(order.TemplateId) || order.Pins == null)
				{
					throw new InvalidOperationException("The contract list is invalid for a finance forecast.");
				}
				if (!CompanySimulation.IsClient(order))
				{
					continue;
				}

				if (simulation.SubscriptionPaused(order))
				{
					pausedSubscriptions++;
					continue;
				}

				long receipt = OrderCatalog.Get(order.TemplateId).Subscription;
				monthlyReceipts.Add(receipt);
				monthlySubscriptionIncome = checked(monthlySubscriptionIncome + receipt);
			}

			long monthlyRent = simulation.MonthlyRentCost;
			long projectedMonthlyOperatingProfit = checked(checked(monthlySubscriptionIncome - monthlyPayroll) - monthlyRent);
			long cash = state.Finance.Cash;
			long debt = state.Finance.Debt;
			long? cashRunwaySeconds = cash == 0 ? 0 : null;
			long projectedReceipts = 0;
			long projectedExpenses = 0;
			long projectedDebtPayments = 0;
			int projectedSettlements = 0;
			long settlementAt = checked(checked(state.GameSeconds / periodSeconds + 1) * periodSeconds);

			while (settlementAt <= horizonEnd)
			{
				projectedSettlements++;
				projectedReceipts = checked(projectedReceipts + monthlySubscriptionIncome);
				foreach (long receipt in monthlyReceipts)
				{
					cash = checked(cash + receipt);
					long debtPaymentAmount = checked(receipt / 10000 * debtRepaymentBasisPoints +
						receipt % 10000 * debtRepaymentBasisPoints / 10000);
					long debtPayment = Math.Min(debtPaymentAmount, debt);
					cash = checked(cash - debtPayment);
					debt -= debtPayment;
					projectedDebtPayments = checked(projectedDebtPayments + debtPayment);
				}

				projectedExpenses = checked(projectedExpenses + monthlyPayroll + monthlyRent);
				Charge(ref cash, ref debt, monthlyPayroll);
				Charge(ref cash, ref debt, monthlyRent);
				if (!cashRunwaySeconds.HasValue && cash == 0)
				{
					cashRunwaySeconds = settlementAt - state.GameSeconds;
				}

				if (settlementAt > horizonEnd - periodSeconds)
				{
					break;
				}

				settlementAt = checked(settlementAt + periodSeconds);
			}

			bool hasActualOperatingPeriod = state.GameSeconds >= periodSeconds;
			return new CompanyFinanceForecast(
				horizonWeeks,
				horizonSeconds,
				state.Finance.Cash,
				state.Finance.Debt,
				state.LastOperatingProfit,
				hasActualOperatingPeriod,
				monthlySubscriptionIncome,
				monthlyPayroll,
				monthlyRent,
				projectedMonthlyOperatingProfit,
				projectedSettlements,
				projectedReceipts,
				projectedExpenses,
				projectedDebtPayments,
				cash,
				debt,
				cashRunwaySeconds,
				pausedSubscriptions
			);
		}

		private static void Charge(ref long cash, ref long debt, long amount)
		{
			long paid = Math.Min(amount, cash);
			cash -= paid;
			debt = checked(debt + amount - paid);
		}
	}
}