using System;
using System.Collections.Generic;

namespace RD.Corporation
{
	public enum CashReason
	{
		Advance,
		Release,
		Refund,
		Subscription,
		Payroll,
		Rent,
		Equipment,
		DebtPayment,
		Hire,
		FurnitureSale,
		Training,
		Expansion,
		EventReward,
		Community,
		FurnitureUndo,
		OfficeMove,
		DismissalCompensation
	}

	[Serializable]
	public sealed class FinanceState
	{
		public long OpeningCash;
		public long Cash;
		public long Debt;
		public long Receipts;
		public long Payments;
		public long NextTransactionId = 1;
		public List<FinanceTransaction> Transactions = new();
	}

	[Serializable]
	public sealed class FinanceTransaction
	{
		public long Id;
		public long At;
		public long Amount;
		public CashReason Reason;
		public int ProjectId;
		public long PeriodId;
	}

	public static class FinanceSystem
	{
		public const int TransactionLimit = 256;

		public static void Initialize(FinanceState state, long openingCash)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (openingCash < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(openingCash));
			}

			state.OpeningCash = openingCash;
			state.Cash = openingCash;
			state.Debt = 0;
			state.Receipts = 0;
			state.Payments = 0;
			state.NextTransactionId = 1;
			state.Transactions = new List<FinanceTransaction>();
		}

		public static long PeriodId(long gameSeconds, long periodSeconds)
		{
			if (gameSeconds < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(gameSeconds));
			}
			if (periodSeconds <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(periodSeconds));
			}

			return gameSeconds / periodSeconds;
		}

		public static bool CanReceive(
			FinanceState state,
			long amount,
			CashReason reason,
			int projectId,
			long gameSeconds,
			long periodSeconds,
			int debtRepaymentBasisPoints = 2500
		)
		{
			return TryPrepareReceipt(state, amount, reason, projectId, gameSeconds, periodSeconds,
				debtRepaymentBasisPoints, out _);
		}

		public static bool CanSpend(FinanceState state, long amount)
		{
			return amount >= 0 && IsValid(state) && amount <= state.Cash;
		}

		public static void Receive(
			FinanceState state,
			long amount,
			CashReason reason,
			int projectId,
			long gameSeconds,
			long periodSeconds,
			int debtRepaymentBasisPoints = 2500
		)
		{
			if (debtRepaymentBasisPoints < 0 || debtRepaymentBasisPoints > 10000)
			{
				throw new ArgumentOutOfRangeException(nameof(debtRepaymentBasisPoints));
			}
			if (amount == 0)
			{
				return;
			}

			if (!TryPrepareReceipt(state, amount, reason, projectId, gameSeconds, periodSeconds,
				debtRepaymentBasisPoints, out FinancePlan plan))
			{
				throw new OverflowException("The receipt would exceed a supported finance balance or transaction ID.");
			}

			Apply(state, plan);
		}

		public static void Spend(
			FinanceState state,
			long amount,
			CashReason reason,
			int projectId,
			long gameSeconds,
			long periodSeconds
		)
		{
			if (amount == 0)
			{
				return;
			}
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			EnsureBalances(state);
			if (!CanSpend(state, amount) || (reason == CashReason.DebtPayment && amount > state.Debt))
			{
				throw new InvalidOperationException("The payment is invalid or exceeds available funds.");
			}

			long cash = checked(state.Cash - amount);
			long payments = checked(state.Payments + amount);
			long debt = reason == CashReason.DebtPayment ? checked(state.Debt - amount) : state.Debt;
			long nextId = state.NextTransactionId;
			FinanceTransaction transaction = CreateTransaction(
				ref nextId,
				-amount,
				reason,
				projectId,
				gameSeconds,
				periodSeconds
			);
			List<FinanceTransaction> transactions = Append(state, transaction);

			state.Cash = cash;
			state.Debt = debt;
			state.Payments = payments;
			state.NextTransactionId = nextId;
			state.Transactions = transactions;
		}

		public static void Charge(
			FinanceState state,
			long amount,
			CashReason reason,
			int projectId,
			long gameSeconds,
			long periodSeconds
		)
		{
			if (amount == 0)
			{
				return;
			}
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (amount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(amount));
			}
			EnsureBalances(state);

			long paid = Math.Min(amount, state.Cash);
			long unpaid = checked(amount - paid);
			long cash = checked(state.Cash - paid);
			long debt = checked(state.Debt + unpaid);
			long payments = checked(state.Payments + paid);
			long nextId = state.NextTransactionId;
			List<FinanceTransaction> transactions = state.Transactions;
			if (paid > 0)
			{
				FinanceTransaction transaction = CreateTransaction(
					ref nextId,
					-paid,
					reason,
					projectId,
					gameSeconds,
					periodSeconds
				);
				transactions = Append(state, transaction);
			}

			state.Cash = cash;
			state.Debt = debt;
			state.Payments = payments;
			state.NextTransactionId = nextId;
			state.Transactions = transactions;
		}

		public static void UpgradeLegacy(FinanceState state, long periodSeconds)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			EnsureBalances(state);

			long openingCash = checked(checked(state.Cash - state.Receipts) + state.Payments);
			if (openingCash < 0)
			{
				throw new InvalidOperationException("The legacy finance balances do not reconcile.");
			}

			state.Transactions ??= new List<FinanceTransaction>();
			long nextId = 1;
			foreach (FinanceTransaction transaction in state.Transactions)
			{
				if (transaction == null)
				{
					throw new InvalidOperationException("The legacy transaction history is invalid.");
				}

				transaction.Id = nextId;
				nextId = checked(nextId + 1);
				transaction.PeriodId = PeriodId(transaction.At, periodSeconds);
			}

			state.OpeningCash = openingCash;
			state.NextTransactionId = nextId;
			if (state.Transactions.Count > TransactionLimit)
			{
				state.Transactions.RemoveRange(0, state.Transactions.Count - TransactionLimit);
			}
		}

		public static void RebucketPeriods(FinanceState state, long periodSeconds)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (periodSeconds <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(periodSeconds));
			}
			if (!IsValid(state))
			{
				throw new InvalidOperationException("The finance snapshot is invalid.");
			}

			foreach (FinanceTransaction transaction in state.Transactions)
				transaction.PeriodId = PeriodId(transaction.At, periodSeconds);
		}

		public static bool IsValid(FinanceState state)
		{
			if (state == null || state.Transactions == null || state.Transactions.Count > TransactionLimit ||
				state.OpeningCash < 0 || state.Cash < 0 || state.Debt < 0 || state.Receipts < 0 || state.Payments < 0 ||
				state.NextTransactionId < 1)
			{
				return false;
			}

			long previousId = 0;
			foreach (FinanceTransaction transaction in state.Transactions)
			{
				if (transaction == null || transaction.Id <= previousId || transaction.Id >= state.NextTransactionId ||
					transaction.At < 0 || transaction.Amount == 0 || transaction.ProjectId < 0 || transaction.PeriodId < 0 ||
					!Enum.IsDefined(typeof(CashReason), transaction.Reason))
				{
					return false;
				}

				previousId = transaction.Id;
			}

			try
			{
				return checked(checked(state.OpeningCash + state.Receipts) - state.Payments) == state.Cash;
			}
			catch (OverflowException)
			{
				return false;
			}
		}

		private static bool TryPrepareReceipt(
			FinanceState state,
			long amount,
			CashReason reason,
			int projectId,
			long gameSeconds,
			long periodSeconds,
			int debtRepaymentBasisPoints,
			out FinancePlan plan
		)
		{
			plan = null;
			if (state == null || state.Transactions == null || amount < 0 || debtRepaymentBasisPoints < 0 ||
				debtRepaymentBasisPoints > 10000 || state.Cash < 0 || state.Debt < 0 ||
				state.Receipts < 0 || state.Payments < 0 || projectId < 0 ||
				!Enum.IsDefined(typeof(CashReason), reason))
			{
				return false;
			}

			try
			{
				long cashAfterReceipt = checked(state.Cash + amount);
				long receipts = checked(state.Receipts + amount);
				long debtPaymentAmount = checked(amount / 10000 * debtRepaymentBasisPoints +
					amount % 10000 * debtRepaymentBasisPoints / 10000);
				long debtPayment = Math.Min(debtPaymentAmount, state.Debt);
				long cash = checked(cashAfterReceipt - debtPayment);
				long debt = checked(state.Debt - debtPayment);
				long payments = checked(state.Payments + debtPayment);
				long nextId = state.NextTransactionId;
				List<FinanceTransaction> additions = new();
				if (amount > 0)
				{
					additions.Add(CreateTransaction(ref nextId, amount, reason, projectId, gameSeconds, periodSeconds));
				}
				if (debtPayment > 0)
				{
					additions.Add(CreateTransaction(ref nextId, -debtPayment, CashReason.DebtPayment, 0, gameSeconds, periodSeconds));
				}

				plan = new FinancePlan(cash, debt, receipts, payments, nextId, Append(state, additions));
				return true;
			}
			catch (OverflowException)
			{
				return false;
			}
		}

		private static FinanceTransaction CreateTransaction(
			ref long nextId,
			long amount,
			CashReason reason,
			int projectId,
			long gameSeconds,
			long periodSeconds
		)
		{
			if (nextId < 1 || projectId < 0 || amount == 0 || !Enum.IsDefined(typeof(CashReason), reason))
			{
				throw new InvalidOperationException("The finance transaction is invalid.");
			}

			long id = nextId;
			nextId = checked(nextId + 1);
			return new FinanceTransaction
			{
				Id = id,
				At = gameSeconds,
				Amount = amount,
				Reason = reason,
				ProjectId = projectId,
				PeriodId = PeriodId(gameSeconds, periodSeconds)
			};
		}

		private static List<FinanceTransaction> Append(FinanceState state, params FinanceTransaction[] additions) =>
			Append(state, new List<FinanceTransaction>(additions));

		private static List<FinanceTransaction> Append(FinanceState state, List<FinanceTransaction> additions)
		{
			List<FinanceTransaction> result = new(state.Transactions);
			result.AddRange(additions);
			int excess = result.Count - TransactionLimit;
			if (excess > 0)
			{
				result.RemoveRange(0, excess);
			}

			return result;
		}

		private static void Apply(FinanceState state, FinancePlan plan)
		{
			state.Cash = plan.Cash;
			state.Debt = plan.Debt;
			state.Receipts = plan.Receipts;
			state.Payments = plan.Payments;
			state.NextTransactionId = plan.NextTransactionId;
			state.Transactions = plan.Transactions;
		}

		private static void EnsureBalances(FinanceState state)
		{
			if (state.Cash < 0 || state.Debt < 0 || state.Receipts < 0 || state.Payments < 0 ||
				state.NextTransactionId < 1 || state.Transactions == null)
			{
				throw new InvalidOperationException("The finance state is invalid.");
			}
		}

		private sealed class FinancePlan
		{
			public FinancePlan(long cash, long debt, long receipts, long payments, long nextTransactionId, List<FinanceTransaction> transactions)
			{
				Cash = cash;
				Debt = debt;
				Receipts = receipts;
				Payments = payments;
				NextTransactionId = nextTransactionId;
				Transactions = transactions;
			}

			public long Cash { get; }
			public long Debt { get; }
			public long Receipts { get; }
			public long Payments { get; }
			public long NextTransactionId { get; }
			public List<FinanceTransaction> Transactions { get; }
		}
	}
}