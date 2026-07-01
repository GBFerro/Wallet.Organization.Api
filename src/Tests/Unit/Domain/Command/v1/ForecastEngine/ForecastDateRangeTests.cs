using FluentAssertions;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.ForecastEngine;

public sealed class ForecastDateRangeTests : UnitTestBase
{
    [Theory]
    [InlineData(2025, 1, 1)]
    [InlineData(2025, 3, 1)]
    [InlineData(2025, 6, 15)]
    [InlineData(2025, 12, 31)]
    public void Should_ResolveEndOfCalendarYear_When_PeriodIsThisYear(
        int year,
        int month,
        int day
    )
    {
        // Arrange
        var start = new DateOnly(year, month, day);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.ThisYear);

        // Assert
        end.Should().Be(new DateOnly(year, 12, 31));
    }

    [Theory]
    [InlineData(2025, 3, 1, 2026, 3, 1)]
    [InlineData(2025, 12, 15, 2026, 12, 15)]
    [InlineData(2024, 2, 29, 2025, 2, 28)] // Leap-year boundary: Feb 29 collapses to Feb 28 in a non-leap year.
    [InlineData(2025, 1, 31, 2026, 1, 31)]
    public void Should_ResolveOneYearAhead_When_PeriodIsYear(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.Year);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Theory]
    [InlineData(2025, 1, 1, 2025, 6, 30)] // Month 1 (Jan) — first semester boundary.
    [InlineData(2025, 5, 31, 2025, 6, 30)] // Month 5 (May) — last day of first-semester window.
    [InlineData(2025, 6, 1, 2025, 12, 31)] // Month 6 (Jun) — first day of second-semester window.
    [InlineData(2025, 7, 15, 2025, 12, 31)] // Month 7 (Jul) — second-semester window.
    [InlineData(2025, 12, 31, 2025, 12, 31)] // Month 12 (Dec) — year end.
    public void Should_ResolveSemesterBoundary_When_PeriodIsThisSemester(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.ThisSemester);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Theory]
    [InlineData(2025, 3, 1, 2025, 9, 1)]
    [InlineData(2025, 6, 15, 2025, 12, 15)]
    [InlineData(2025, 8, 31, 2026, 2, 28)] // Year/month rollover with end-of-month clamping.
    [InlineData(2025, 1, 15, 2025, 7, 15)]
    public void Should_ResolveSixMonthsAhead_When_PeriodIsSemester(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.Semester);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Theory]
    [InlineData(2025, 1, 1, 2025, 4, 30)] // Month 1 (Jan) — Q1 window.
    [InlineData(2025, 3, 31, 2025, 4, 30)] // Month 3 (Mar) — last day of Q1 window.
    [InlineData(2025, 4, 1, 2025, 8, 31)] // Month 4 (Apr) — Q2 window start.
    [InlineData(2025, 5, 15, 2025, 8, 31)] // Month 5 (May) — Q2 window middle.
    [InlineData(2025, 7, 31, 2025, 8, 31)] // Month 7 (Jul) — Q2 window end.
    [InlineData(2025, 8, 1, 2025, 12, 31)] // Month 8 (Aug) — Q3 window start.
    [InlineData(2025, 10, 15, 2025, 12, 31)] // Month 10 (Oct) — Q4 window.
    [InlineData(2025, 12, 31, 2025, 12, 31)] // Month 12 (Dec) — year end.
    public void Should_ResolveQuarterBoundary_When_PeriodIsThisQuarter(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.ThisQuarter);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Theory]
    [InlineData(2025, 3, 1, 2025, 7, 1)] // Spec example: AddMonths(4) from March 1st.
    [InlineData(2025, 1, 1, 2025, 5, 1)]
    [InlineData(2025, 9, 1, 2026, 1, 1)] // Year rollover.
    [InlineData(2025, 6, 15, 2025, 10, 15)]
    public void Should_ResolveFourMonthsAhead_When_PeriodIsQuarter(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.Quarter);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Theory]
    [InlineData(2025, 1, 15, 2025, 3, 31)] // Month 1 (Jan) — T1 window.
    [InlineData(2025, 2, 28, 2025, 3, 31)] // Month 2 (Feb) — last day of T1 window.
    [InlineData(2025, 3, 1, 2025, 6, 30)] // Month 3 (Mar) — T2 window start.
    [InlineData(2025, 5, 31, 2025, 6, 30)] // Month 5 (May) — last day of T2 window.
    [InlineData(2025, 6, 1, 2025, 9, 30)] // Month 6 (Jun) — T3 window start.
    [InlineData(2025, 8, 31, 2025, 9, 30)] // Month 8 (Aug) — last day of T3 window.
    [InlineData(2025, 9, 1, 2025, 12, 31)] // Month 9 (Sep) — T4 window start.
    [InlineData(2025, 11, 15, 2025, 12, 31)] // Month 11 (Nov) — T4 window middle.
    [InlineData(2025, 12, 31, 2025, 12, 31)] // Month 12 (Dec) — year end.
    public void Should_ResolveTrimesterBoundary_When_PeriodIsThisTrimester(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.ThisTrimester);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Theory]
    [InlineData(2025, 3, 1, 2025, 6, 1)]
    [InlineData(2025, 6, 15, 2025, 9, 15)]
    [InlineData(2025, 11, 30, 2026, 2, 28)] // Year/month rollover with end-of-month clamping.
    [InlineData(2025, 1, 15, 2025, 4, 15)]
    public void Should_ResolveThreeMonthsAhead_When_PeriodIsTrimester(
        int startYear,
        int startMonth,
        int startDay,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        // Arrange
        var start = new DateOnly(startYear, startMonth, startDay);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.Trimester);

        // Assert
        end.Should().Be(new DateOnly(expectedYear, expectedMonth, expectedDay));
    }

    [Fact]
    public void Should_ReturnStartDate_When_PeriodIsUnknown()
    {
        // Arrange — default arm of the switch is the catch-all fallback.
        var start = new DateOnly(2025, 3, 1);

        // Act
        var end = ForecastDateRange.ResolveEndDate(start, PeriodEnum.None);

        // Assert
        end.Should().Be(start);
    }
}
