using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Services.v1.Forecast;

public static class RecurrenceExpander
{
    public static IEnumerable<DateOnly> Occurrences(
        DateOnly firstOccurrence,
        RecurrenceType recurrence,
        int? installments,
        DateOnly untilExclusive
    )
    {
        if (recurrence is RecurrenceType.OneTime or RecurrenceType.None)
        {
            if (firstOccurrence < untilExclusive)
            {
                yield return firstOccurrence;
            }
            yield break;
        }

        var limit = installments ?? int.MaxValue;

        for (var step = 0; step < limit; step++)
        {
            var occurrence = Shift(firstOccurrence, recurrence, step);
            if (occurrence >= untilExclusive)
            {
                yield break;
            }

            yield return occurrence;
        }
    }

    private static DateOnly Shift(
        DateOnly anchor,
        RecurrenceType recurrence,
        int steps
    ) =>
        recurrence switch
        {
            RecurrenceType.Daily => anchor.AddDays(steps),
            RecurrenceType.Weekly => anchor.AddDays(steps * 7),
            RecurrenceType.Monthly => anchor.AddMonths(steps),
            RecurrenceType.Yearly => anchor.AddYears(steps),
            _ => throw new ArgumentOutOfRangeException(
                nameof(recurrence),
                recurrence,
                ErrorCatalog.ForecastRecurrenceNotSupported
            ),
        };
}
