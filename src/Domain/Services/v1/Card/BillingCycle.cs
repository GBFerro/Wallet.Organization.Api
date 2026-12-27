using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Services.v1.Card;

public static class BillingCycle
{
    public static DateOnly FirstDueDate(
        DateOnly purchaseDate,
        int closingDay,
        int dueDay
    )
    {
        var closingDate = ClosingDateFor(purchaseDate, closingDay);

        var dueMonth = dueDay > closingDay ? closingDate : closingDate.AddMonths(1);

        return OnDayOfMonth(dueMonth, dueDay);
    }

    public static DateOnly DueDateFor(
        DateOnly purchaseDate,
        int closingDay,
        int dueDay,
        int installment
    )
    {
        if (installment < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(installment),
                installment,
                ErrorCatalog.PaymentInstallmentInvalid
            );
        }

        var firstDueDate = FirstDueDate(purchaseDate, closingDay, dueDay);

        return OnDayOfMonth(firstDueDate.AddMonths(installment - 1), dueDay);
    }

    private static DateOnly ClosingDateFor(DateOnly purchaseDate, int closingDay)
    {
        var closingThisMonth = OnDayOfMonth(purchaseDate, closingDay);

        return purchaseDate <= closingThisMonth
            ? closingThisMonth
            : OnDayOfMonth(closingThisMonth.AddMonths(1), closingDay);
    }

    private static DateOnly OnDayOfMonth(DateOnly month, int day) =>
        new(month.Year, month.Month, Math.Min(day, DaysIn(month)));

    private static int DaysIn(DateOnly month) =>
        DateTime.DaysInMonth(month.Year, month.Month);
}
