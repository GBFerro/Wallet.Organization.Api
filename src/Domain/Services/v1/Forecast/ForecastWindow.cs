using System.Collections.Frozen;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Services.v1.Forecast;

public static class ForecastWindow
{
    private readonly record struct PeriodSpec(int LengthInMonths, bool CalendarAligned);

    private static readonly FrozenDictionary<Period, PeriodSpec> Specs = new Dictionary<
        Period,
        PeriodSpec
    >
    {
        [Period.RestOfQuarter] = new(3, CalendarAligned: true),
        [Period.RestOfSemester] = new(6, CalendarAligned: true),
        [Period.RestOfYear] = new(12, CalendarAligned: true),
        [Period.NextThreeMonths] = new(3, CalendarAligned: false),
        [Period.NextSixMonths] = new(6, CalendarAligned: false),
        [Period.NextTwelveMonths] = new(12, CalendarAligned: false),
    }.ToFrozenDictionary();

    public static bool IsSupported(Period period) => Specs.ContainsKey(period);

    public static DateRange For(DateOnly today, Period period)
    {
        if (!Specs.TryGetValue(period, out var spec))
        {
            throw new ArgumentOutOfRangeException(
                nameof(period),
                period,
                ErrorCatalog.ForecastPeriodInvalid
            );
        }

        var start = new DateOnly(today.Year, today.Month, 1);

        var endExclusive = spec.CalendarAligned
            ? CalendarBucketEndExclusive(start, spec.LengthInMonths)
            : start.AddMonths(spec.LengthInMonths);

        return DateRange.Create(start, endExclusive);
    }

    private static DateOnly CalendarBucketEndExclusive(
        DateOnly monthStart,
        int lengthInMonths
    )
    {
        var bucketIndex = (monthStart.Month - 1) / lengthInMonths;
        var bucketStart = new DateOnly(
            monthStart.Year,
            bucketIndex * lengthInMonths + 1,
            1
        );
        return bucketStart.AddMonths(lengthInMonths);
    }
}
