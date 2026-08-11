using System.Runtime.InteropServices;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Shared.v1.ValueObjects;

[StructLayout(LayoutKind.Auto)]
public readonly record struct DateRange
{
    public DateOnly Start { get; }
    public DateOnly EndExclusive { get; }

    private DateRange(DateOnly start, DateOnly endExclusive) =>
        (Start, EndExclusive) = (start, endExclusive);

    public static DateRange Create(DateOnly start, DateOnly endExclusive) =>
        endExclusive <= start
            ? throw new ArgumentOutOfRangeException(
                nameof(endExclusive),
                endExclusive,
                ErrorCatalog.DateRangeInvalid
            )
            : new DateRange(start, endExclusive);

    public DateOnly LastDay => EndExclusive.AddDays(-1);
    public int TotalDays => EndExclusive.DayNumber - Start.DayNumber;

    public bool Contains(DateOnly date) => date >= Start && date < EndExclusive;

    public IEnumerable<DateOnly> Days()
    {
        for (var day = Start; day < EndExclusive; day = day.AddDays(1))
        {
            yield return day;
        }
    }
}
