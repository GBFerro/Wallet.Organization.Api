using NSubstitute;
using Shouldly;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1.Forecast;
using Wallet.Organization.Domain.Models.v1.Settings;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.Forecast;

public sealed class ForecastHandlerTest
{
    private readonly IForecastDataSource _dataSource =
        Substitute.For<IForecastDataSource>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();

    public ForecastHandlerTest() =>
        DataSourceReturns(new ForecastDataSetModel(0m, [], []));

    private void DataSourceReturns(ForecastDataSetModel data) =>
        _dataSource
            .GetForecastDataAsync(Arg.Any<DateRange>(), Arg.Any<CancellationToken>())
            .Returns(data);

    private void ClockAt(DateTimeOffset utcNow) => _clock.GetUtcNow().Returns(utcNow);

    private ForecastHandler Handler(string? timeZoneId = "America/Sao_Paulo") =>
        new(_dataSource, _clock, new AppSettings { BusinessTimeZoneId = timeZoneId });

    private async Task<DateRange> CapturedRangeFor(
        Period period,
        ForecastHandler? handler = null
    )
    {
        await (handler ?? Handler()).Handle(
            new ForecastCommand { Period = period },
            TestContext.Current.CancellationToken
        );

        var call = _dataSource
            .ReceivedCalls()
            .Single(c =>
                c.GetMethodInfo()
                    .Name.Equals(
                        nameof(IForecastDataSource.GetForecastDataAsync),
                        StringComparison.OrdinalIgnoreCase
                    )
            );

        return (DateRange)call.GetArguments()[0]!;
    }

    [Fact]
    public async Task Handle_AtMonthBoundary_ShouldUseBusinessTimeZoneNotUtc()
    {
        // 31 March at 21:30 in Sao Paulo is already 1 April 00:30 in UTC.
        // Using UTC would push the whole window one quarter forward.
        ClockAt(new DateTimeOffset(2026, 4, 1, 0, 30, 0, TimeSpan.Zero));

        var range = await CapturedRangeFor(Period.RestOfQuarter);

        range.Start.ShouldBe(new DateOnly(2026, 3, 1));
        range.EndExclusive.ShouldBe(new DateOnly(2026, 4, 1));
    }

    [Fact]
    public async Task Handle_ShouldRespectConfiguredTimeZone()
    {
        ClockAt(new DateTimeOffset(2026, 4, 1, 0, 30, 0, TimeSpan.Zero));

        // Same instant, configured as UTC: the current day is now 1 April.
        var range = await CapturedRangeFor(Period.RestOfQuarter, Handler("UTC"));

        range.Start.ShouldBe(new DateOnly(2026, 4, 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WhenTimeZoneIsNotConfigured_ShouldFallBackToSaoPaulo(
        string? configured
    )
    {
        ClockAt(new DateTimeOffset(2026, 4, 1, 0, 30, 0, TimeSpan.Zero));

        var range = await CapturedRangeFor(Period.RestOfQuarter, Handler(configured));

        range.Start.ShouldBe(new DateOnly(2026, 3, 1));
    }

    [Fact]
    public async Task Handle_ShouldExposeInclusiveEndDateInContract()
    {
        ClockAt(new DateTimeOffset(2026, 3, 15, 12, 0, 0, TimeSpan.Zero));

        var result = await Handler()
            .Handle(
                new ForecastCommand { Period = Period.RestOfQuarter },
                TestContext.Current.CancellationToken
            );

        result.IsSuccess.ShouldBeTrue();
        // The internal window ends at 1 April exclusive; the contract exposes 31 March.
        result.Data.StartDate.ShouldBe(new DateOnly(2026, 3, 1));
        result.Data.EndDate.ShouldBe(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public async Task Handle_ShouldProjectOneEntryPerDayInWindow()
    {
        ClockAt(new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero));

        var result = await Handler()
            .Handle(
                new ForecastCommand { Period = Period.NextThreeMonths },
                TestContext.Current.CancellationToken
            );

        // Jan (31) + Feb (28) + Mar (31) = 90 days in 2026.
        result.Data.Projections.Count.ShouldBe(90);
        result.Data.Projections[0].Date.ShouldBe(new DateOnly(2026, 1, 1));
        result.Data.Projections[^1].Date.ShouldBe(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public async Task Handle_ShouldPropagateCalculatedBalancesToResponse()
    {
        ClockAt(new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero));
        DataSourceReturns(
            new ForecastDataSetModel(
                OneOffBalanceBeforeWindow: 1_000m,
                OneOffTransactionsInWindow:
                [
                    ForecastBuilders.Expense(new DateOnly(2026, 1, 20), 250m),
                ],
                RecurringTemplates: []
            )
        );

        var result = await Handler()
            .Handle(
                new ForecastCommand { Period = Period.RestOfQuarter },
                TestContext.Current.CancellationToken
            );

        result.Data.OpeningBalance.ShouldBe(1_000m);
        result.Data.ClosingBalance.ShouldBe(750m);
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationTokenToDataSource()
    {
        ClockAt(new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero));
        using var cts = new CancellationTokenSource();

        await Handler()
            .Handle(new ForecastCommand { Period = Period.RestOfYear }, cts.Token);

        await _dataSource
            .Received(1)
            .GetForecastDataAsync(Arg.Any<DateRange>(), cts.Token);
    }

    [Fact]
    public async Task Handle_WhenPeriodIsNotSupported_ShouldThrowBeforeQueryingDataSource()
    {
        ClockAt(new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero));

        await Should.ThrowAsync<ArgumentOutOfRangeException>(async () =>
            await Handler()
                .Handle(
                    new ForecastCommand { Period = Period.None },
                    TestContext.Current.CancellationToken
                )
        );

        await _dataSource
            .DidNotReceiveWithAnyArgs()
            .GetForecastDataAsync(default, TestContext.Current.CancellationToken);
    }
}
