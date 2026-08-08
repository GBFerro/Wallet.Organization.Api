using Shouldly;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Services.v1.Forecast;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.Forecast;

public sealed class ForecastWindowTest
{
    [Theory]
    [InlineData(2026, 3, Period.RestOfQuarter, 2026, 4, 1)]
    [InlineData(2026, 4, Period.RestOfQuarter, 2026, 7, 1)]
    [InlineData(2026, 6, Period.RestOfQuarter, 2026, 7, 1)]
    [InlineData(2026, 6, Period.RestOfSemester, 2026, 7, 1)]
    [InlineData(2026, 7, Period.RestOfSemester, 2027, 1, 1)]
    [InlineData(2026, 12, Period.RestOfYear, 2027, 1, 1)]
    [InlineData(2026, 11, Period.NextThreeMonths, 2027, 2, 1)]
    [InlineData(2026, 3, Period.NextTwelveMonths, 2027, 3, 1)]
    public void For_WhenPeriodIsSupported_ShouldCloseWindowAtExpectedBoundary(
        int year,
        int month,
        Period period,
        int expectedYear,
        int expectedMonth,
        int expectedDay
    )
    {
        var range = ForecastWindow.For(new DateOnly(year, month, 15), period);

        range.EndExclusive.ShouldBe(
            new DateOnly(expectedYear, expectedMonth, expectedDay)
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    [InlineData(28)]
    [InlineData(31)]
    public void For_ShouldAnchorStartAtFirstDayOfCurrentMonth(int dayOfMonth)
    {
        var range = ForecastWindow.For(
            new DateOnly(2026, 1, dayOfMonth),
            Period.RestOfYear
        );

        range.Start.ShouldBe(new DateOnly(2026, 1, 1));
    }

    [Theory]
    [InlineData(Period.None)]
    [InlineData((Period)99)]
    public void For_WhenPeriodIsNotSupported_ShouldThrow(Period period)
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            ForecastWindow.For(new DateOnly(2026, 3, 15), period)
        );
    }

    [Fact]
    public void For_WhenRestOfQuarterInDecember_ShouldProjectOnlyDecember()
    {
        var range = ForecastWindow.For(
            new DateOnly(2026, 12, 20),
            Period.RestOfQuarter
        );

        range.TotalDays.ShouldBe(31);
    }

    [Theory]
    [InlineData(Period.RestOfQuarter)]
    [InlineData(Period.RestOfSemester)]
    [InlineData(Period.RestOfYear)]
    [InlineData(Period.NextThreeMonths)]
    [InlineData(Period.NextSixMonths)]
    [InlineData(Period.NextTwelveMonths)]
    public void IsSupported_WhenPeriodIsSupported_ShouldAgreeWithFor(Period period)
    {
        ForecastWindow.IsSupported(period).ShouldBeTrue();

        Should.NotThrow(() => ForecastWindow.For(new DateOnly(2026, 3, 15), period));
    }

    [Theory]
    [InlineData(Period.None)]
    [InlineData((Period)99)]
    public void IsSupported_WhenPeriodIsNotSupported_ShouldReturnFalse(Period period)
    {
        ForecastWindow.IsSupported(period).ShouldBeFalse();
    }
}
