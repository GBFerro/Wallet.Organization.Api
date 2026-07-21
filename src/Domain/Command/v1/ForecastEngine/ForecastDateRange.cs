using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public static class ForecastDateRange
{
    public static DateOnly ResolveEndDate(DateOnly startDate, Period period) =>
        period switch
        {
            Period.ThisYear => new DateOnly(startDate.Year, 12, 31),
            Period.Year => startDate.AddYears(1),
            Period.ThisSemester => startDate.Month < 6
                ? new DateOnly(startDate.Year, 6, 30)
                : new DateOnly(startDate.Year, 12, 31),
            Period.Semester => startDate.AddMonths(6),
            Period.ThisQuarter => startDate.Month < 4
                ? new DateOnly(startDate.Year, 4, 30)
            : startDate.Month < 8 ? new DateOnly(startDate.Year, 8, 31)
            : new DateOnly(startDate.Year, 12, 31),
            Period.Quarter => startDate.AddMonths(4),
            Period.ThisTrimester => startDate.Month < 3
                ? new DateOnly(startDate.Year, 3, 31)
            : startDate.Month < 6 ? new DateOnly(startDate.Year, 6, 30)
            : startDate.Month < 9 ? new DateOnly(startDate.Year, 9, 30)
            : new DateOnly(startDate.Year, 12, 31),
            Period.Trimester => startDate.AddMonths(3),
            _ => startDate,
        };
}
