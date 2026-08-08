using Shouldly;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Models.v1.Forecast;
using Wallet.Organization.Domain.Services.v1.Forecast;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Services.v1.Forecast;

public sealed class ForecastCalculatorTest
{
    private static readonly DateRange January = DateRange.Create(
        new DateOnly(2026, 1, 1),
        new DateOnly(2026, 2, 1)
    );

    private static ForecastDataSetModel DataSet(
        decimal balanceBefore = 0m,
        IReadOnlyList<TransactionModel>? oneOff = null,
        IReadOnlyList<TransactionModel>? recurring = null
    ) => new(balanceBefore, oneOff ?? [], recurring ?? []);

    [Fact]
    public void Calculate_ShouldProduceOneProjectionPerDayInWindow()
    {
        var forecast = ForecastCalculator.Calculate(January, DataSet());

        forecast.Projections.Count.ShouldBe(31);
        forecast.Projections[0].Date.ShouldBe(new DateOnly(2026, 1, 1));
        forecast.Projections[^1].Date.ShouldBe(new DateOnly(2026, 1, 31));
    }

    [Fact]
    public void Calculate_ShouldTakeOpeningBalanceFromBeforeWindow()
    {
        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(balanceBefore: 1_500m)
        );

        forecast.OpeningBalance.ShouldBe(1_500m);
        forecast.Projections[0].OpeningBalance.ShouldBe(1_500m);
    }

    [Fact]
    public void Calculate_WhenRecurrenceStartsBeforeWindow_ShouldFoldItIntoOpeningBalance()
    {
        var salary = ForecastBuilders.Income(
            new DateOnly(2025, 11, 5),
            1_000m,
            frequency: RecurrenceType.Monthly
        );

        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(balanceBefore: 0m, recurring: [salary])
        );

        // Nov + Dec 2025 occur before the window: 2 x 1,000.
        forecast.OpeningBalance.ShouldBe(2_000m);

        var fifth = forecast.Projections.Single(p =>
            p.Date == new DateOnly(2026, 1, 5)
        );
        fifth.Income.ShouldBe(1_000m);
    }

    [Fact]
    public void Calculate_ShouldCarryClosingBalanceIntoNextDayOpening()
    {
        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(
                balanceBefore: 100m,
                oneOff: [ForecastBuilders.Expense(new DateOnly(2026, 1, 10), 40m)]
            )
        );

        for (var i = 1; i < forecast.Projections.Count; i++)
        {
            forecast
                .Projections[i]
                .OpeningBalance.ShouldBe(
                    forecast.Projections[i - 1].ClosingBalance,
                    $"day {forecast.Projections[i].Date} should open with the "
                        + "previous day's closing balance"
                );
        }
    }

    [Fact]
    public void Calculate_ShouldAddIncomeAndSubtractExpenses()
    {
        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(
                balanceBefore: 0m,
                oneOff:
                [
                    ForecastBuilders.Income(new DateOnly(2026, 1, 5), 300m),
                    ForecastBuilders.Expense(new DateOnly(2026, 1, 5), 120m),
                ]
            )
        );

        var day = forecast.Projections.Single(p => p.Date == new DateOnly(2026, 1, 5));

        day.Income.ShouldBe(300m);
        day.TotalExpenses.ShouldBe(120m);
        day.NetChange.ShouldBe(180m);
        day.ClosingBalance.ShouldBe(180m);
        forecast.ClosingBalance.ShouldBe(180m);
    }

    [Theory]
    [InlineData(PaymentMethodType.CreditCard)]
    public void Calculate_WhenPaidByCreditCard_ShouldUseCreditCardBucket(
        PaymentMethodType method
    )
    {
        var day = DayWithSingleExpense(method);

        day.CreditCardExpenses.ShouldBe(90m);
        day.CashEquivalentExpenses.ShouldBe(0m);
        day.OtherExpenses.ShouldBe(0m);
    }

    [Theory]
    [InlineData(PaymentMethodType.Pix)]
    [InlineData(PaymentMethodType.Cash)]
    [InlineData(PaymentMethodType.DebitCard)]
    public void Calculate_WhenPaidByCashEquivalent_ShouldUseCashEquivalentBucket(
        PaymentMethodType method
    )
    {
        var day = DayWithSingleExpense(method);

        day.CashEquivalentExpenses.ShouldBe(90m);
        day.CreditCardExpenses.ShouldBe(0m);
        day.OtherExpenses.ShouldBe(0m);
    }

    [Theory]
    [InlineData(PaymentMethodType.Other)]
    [InlineData(PaymentMethodType.None)]
    public void Calculate_WhenPaymentMethodIsUncategorized_ShouldUseOtherBucket(
        PaymentMethodType method
    )
    {
        var day = DayWithSingleExpense(method);

        day.OtherExpenses.ShouldBe(90m);
        day.CreditCardExpenses.ShouldBe(0m);
        day.CashEquivalentExpenses.ShouldBe(0m);
    }

    [Fact]
    public void Calculate_ShouldSumBucketsIntoTotalExpenses()
    {
        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(
                oneOff:
                [
                    ForecastBuilders.Expense(
                        new DateOnly(2026, 1, 8),
                        100m,
                        PaymentMethodType.CreditCard
                    ),
                    ForecastBuilders.Expense(
                        new DateOnly(2026, 1, 8),
                        30m,
                        PaymentMethodType.Pix
                    ),
                    ForecastBuilders.Expense(
                        new DateOnly(2026, 1, 8),
                        7m,
                        PaymentMethodType.Other
                    ),
                ]
            )
        );

        var day = forecast.Projections.Single(p => p.Date == new DateOnly(2026, 1, 8));

        day.CreditCardExpenses.ShouldBe(100m);
        day.CashEquivalentExpenses.ShouldBe(30m);
        day.OtherExpenses.ShouldBe(7m);
        day.TotalExpenses.ShouldBe(137m);
    }

    [Fact]
    public void Calculate_WhenInstallmentsFitWindow_ShouldChargeOncePerMonth()
    {
        var quarter = DateRange.Create(
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 4, 1)
        );

        var installments = ForecastBuilders.Expense(
            new DateOnly(2026, 1, 10),
            200m,
            PaymentMethodType.CreditCard,
            frequency: RecurrenceType.Monthly,
            installment: 3
        );

        var forecast = ForecastCalculator.Calculate(
            quarter,
            DataSet(recurring: [installments])
        );

        var charged = forecast
            .Projections.Where(p => p.TotalExpenses > 0)
            .Select(p => p.Date)
            .ToList();

        charged.ShouldBe([
            new DateOnly(2026, 1, 10),
            new DateOnly(2026, 2, 10),
            new DateOnly(2026, 3, 10),
        ]);
        forecast.ClosingBalance.ShouldBe(-600m);
    }

    [Fact]
    public void Calculate_WhenInstallmentsExceedWindow_ShouldProjectOnlyThoseInside()
    {
        var installments = ForecastBuilders.Expense(
            new DateOnly(2026, 1, 10),
            200m,
            frequency: RecurrenceType.Monthly,
            installment: 12
        );

        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(recurring: [installments])
        );

        // Only the January instalment lands inside; the other eleven fall outside.
        forecast.ClosingBalance.ShouldBe(-200m);
    }

    [Fact]
    public void Calculate_WhenDayHasNoEntries_ShouldKeepBalanceUnchanged()
    {
        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(balanceBefore: 500m)
        );

        forecast.Projections.ShouldAllBe(p => p.NetChange == 0m);
        forecast.ClosingBalance.ShouldBe(500m);
    }

    private static DailyProjectionModel DayWithSingleExpense(PaymentMethodType method)
    {
        var forecast = ForecastCalculator.Calculate(
            January,
            DataSet(
                oneOff:
                [
                    ForecastBuilders.Expense(new DateOnly(2026, 1, 12), 90m, method),
                ]
            )
        );

        return forecast.Projections.Single(p => p.Date == new DateOnly(2026, 1, 12));
    }
}
