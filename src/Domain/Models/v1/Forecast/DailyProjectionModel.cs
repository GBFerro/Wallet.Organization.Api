using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Extensions;

namespace Wallet.Organization.Domain.Models.v1.Forecast;

public sealed class DailyProjectionModel
{
    private DailyProjectionModel(
        DateOnly date,
        decimal openingBalance,
        decimal income,
        decimal creditCardExpenses,
        decimal cashEquivalentExpenses,
        decimal otherExpenses
    )
    {
        Date = date;
        OpeningBalance = openingBalance;
        Income = income;
        CreditCardExpenses = creditCardExpenses;
        CashEquivalentExpenses = cashEquivalentExpenses;
        OtherExpenses = otherExpenses;
    }

    public DateOnly Date { get; }
    public decimal OpeningBalance { get; }
    public decimal Income { get; }
    public decimal CreditCardExpenses { get; }
    public decimal CashEquivalentExpenses { get; }
    public decimal OtherExpenses { get; }

    public decimal TotalExpenses =>
        CreditCardExpenses + CashEquivalentExpenses + OtherExpenses;
    public decimal NetChange => Income - TotalExpenses;
    public decimal ClosingBalance => OpeningBalance + NetChange;

    public static DailyProjectionModel Create(
        DateOnly date,
        decimal openingBalance,
        IEnumerable<ProjectedEntryModel> entries
    )
    {
        decimal income = 0m,
            credit = 0m,
            cash = 0m,
            other = 0m;

        foreach (var entry in entries)
        {
            if (entry.Type == TransactionType.Income)
            {
                income += entry.Amount;
                continue;
            }

            switch (entry.Method.ToExpenseBucket())
            {
                case ExpenseBucket.CreditCard:
                    credit += entry.Amount;
                    break;
                case ExpenseBucket.CashEquivalent:
                    cash += entry.Amount;
                    break;
                default:
                    other += entry.Amount;
                    break;
            }
        }

        return new DailyProjectionModel(
            date,
            openingBalance,
            income,
            credit,
            cash,
            other
        );
    }
}
