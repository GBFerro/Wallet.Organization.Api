using Shouldly;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Services.v1.Forecast;

namespace Wallet.Organization.Tests.Unit.Domain.Services.v1.Forecast;

public sealed class RecurrenceExpanderTest
{
    private static readonly DateOnly Anchor = new(2026, 1, 15);
    private static readonly DateOnly WindowWideEnoughToNotLimit = new(2030, 1, 1);

    private static List<DateOnly> Expand(
        RecurrenceType recurrence,
        int? installments,
        DateOnly untilExclusive,
        DateOnly? firstOccurrence = null
    ) =>
        [
            .. RecurrenceExpander.Occurrences(
                firstOccurrence ?? Anchor,
                recurrence,
                installments,
                untilExclusive
            ),
        ];

    [Theory]
    [InlineData(RecurrenceType.OneTime)]
    [InlineData(RecurrenceType.None)]
    public void Occurrences_WhenNotRecurring_ShouldYieldOnlyFirstOccurrence(
        RecurrenceType recurrence
    )
    {
        var occurrences = Expand(
            recurrence,
            installments: null,
            new DateOnly(2026, 12, 1)
        );

        occurrences.ShouldHaveSingleItem().ShouldBe(Anchor);
    }

    [Theory]
    [InlineData(RecurrenceType.OneTime)]
    [InlineData(RecurrenceType.None)]
    public void Occurrences_WhenNotRecurringAndOutsideWindow_ShouldYieldNothing(
        RecurrenceType recurrence
    )
    {
        var occurrences = Expand(recurrence, installments: null, Anchor);

        occurrences.ShouldBeEmpty();
    }

    [Fact]
    public void Occurrences_WhenDaily_ShouldAdvanceOneDayPerStep()
    {
        var occurrences = Expand(
            RecurrenceType.Daily,
            installments: null,
            new DateOnly(2026, 1, 19)
        );

        occurrences.ShouldBe([
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 1, 16),
            new DateOnly(2026, 1, 17),
            new DateOnly(2026, 1, 18),
        ]);
    }

    [Fact]
    public void Occurrences_WhenWeekly_ShouldAdvanceSevenDaysPerStep()
    {
        var occurrences = Expand(
            RecurrenceType.Weekly,
            installments: null,
            new DateOnly(2026, 2, 6)
        );

        occurrences.ShouldBe([
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 1, 22),
            new DateOnly(2026, 1, 29),
            new DateOnly(2026, 2, 5),
        ]);
    }

    [Fact]
    public void Occurrences_WhenYearly_ShouldAdvanceOneYearPerStep()
    {
        var occurrences = Expand(
            RecurrenceType.Yearly,
            installments: null,
            new DateOnly(2029, 1, 1)
        );

        occurrences.ShouldBe([
            new DateOnly(2026, 1, 15),
            new DateOnly(2027, 1, 15),
            new DateOnly(2028, 1, 15),
        ]);
    }

    [Fact]
    public void Occurrences_WhenInstallmentsAreSet_ShouldLimitOccurrenceCount()
    {
        var occurrences = Expand(
            RecurrenceType.Monthly,
            installments: 3,
            WindowWideEnoughToNotLimit
        );

        occurrences.Count.ShouldBe(3);
        occurrences.ShouldBe([
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 2, 15),
            new DateOnly(2026, 3, 15),
        ]);
    }

    [Fact]
    public void Occurrences_WhenInstallmentsAreNull_ShouldBeBoundedOnlyByWindow()
    {
        var occurrences = Expand(
            RecurrenceType.Monthly,
            installments: null,
            new DateOnly(2026, 5, 1)
        );

        occurrences.ShouldBe([
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 2, 15),
            new DateOnly(2026, 3, 15),
            new DateOnly(2026, 4, 15),
        ]);
    }

    [Fact]
    public void Occurrences_WhenRecurrenceStartsAfterWindow_ShouldYieldNothing()
    {
        var occurrences = Expand(
            RecurrenceType.Monthly,
            installments: 12,
            untilExclusive: new DateOnly(2026, 1, 1),
            firstOccurrence: new DateOnly(2026, 6, 10)
        );

        occurrences.ShouldBeEmpty();
    }

    [Fact]
    public void Occurrences_WhenMonthlyAnchoredOn31st_ShouldClampToLastDayOfShorterMonth()
    {
        var occurrences = Expand(
            RecurrenceType.Monthly,
            installments: 4,
            untilExclusive: new DateOnly(2027, 1, 1),
            firstOccurrence: new DateOnly(2026, 1, 31)
        );

        // AddMonths clamps to the last valid day: 31 Jan -> 28 Feb (2026 is not a
        // leap year).
        occurrences.ShouldBe([
            new DateOnly(2026, 1, 31),
            new DateOnly(2026, 2, 28),
            new DateOnly(2026, 3, 31),
            new DateOnly(2026, 4, 30),
        ]);
    }

    [Fact]
    public void Occurrences_WhenRecurrenceIsNotSupported_ShouldThrowOnEnumeration()
    {
        // The method is an iterator: the exception only surfaces once consumed.
        Should.Throw<ArgumentOutOfRangeException>(() =>
            Expand(RecurrenceType.Custom, installments: 3, new DateOnly(2027, 1, 1))
        );
    }

    [Fact]
    public void Occurrences_WhenRecurrenceIsUnbounded_ShouldEnumerateLazily()
    {
        var occurrences = RecurrenceExpander.Occurrences(
            Anchor,
            RecurrenceType.Daily,
            installments: null,
            untilExclusive: DateOnly.MaxValue
        );

        // Were the implementation eager, this would never terminate.
        occurrences
            .Take(3)
            .ShouldBe([
                new DateOnly(2026, 1, 15),
                new DateOnly(2026, 1, 16),
                new DateOnly(2026, 1, 17),
            ]);
    }
}
