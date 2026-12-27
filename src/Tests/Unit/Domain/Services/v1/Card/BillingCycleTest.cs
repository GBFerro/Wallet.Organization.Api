using Shouldly;
using Wallet.Organization.Domain.Services.v1.Card;

namespace Wallet.Organization.Tests.Unit.Domain.Services.v1.Card;

public sealed class BillingCycleTest
{
    private const int ClosingDay = 20;
    private const int DueDay = 25;

    private static readonly (
        DateOnly Date,
        int Installments,
        decimal Amount
    )[] CardXPurchases =
    [
        (new DateOnly(2026, 7, 10), 12, 500m),
        (new DateOnly(2026, 8, 6), 1, 60m),
        (new DateOnly(2026, 8, 9), 3, 120m),
    ];

    private static decimal ChargedOn(DateOnly date) =>
        CardXPurchases
            .SelectMany(purchase =>
                Enumerable
                    .Range(1, purchase.Installments)
                    .Select(installment => new
                    {
                        DueDate = BillingCycle.DueDateFor(
                            purchase.Date,
                            ClosingDay,
                            DueDay,
                            installment
                        ),
                        purchase.Amount,
                    })
            )
            .Where(entry => entry.DueDate == date)
            .Sum(entry => entry.Amount);

    [Theory]
    [InlineData(2026, 7, 25, 500)]
    [InlineData(2026, 8, 25, 680)]
    [InlineData(2026, 9, 25, 620)]
    public void DueDateFor_ShouldChargeEachInvoiceOnItsDueDate(
        int year,
        int month,
        int day,
        int expected
    )
    {
        ChargedOn(new DateOnly(year, month, day)).ShouldBe(expected);
    }

    [Theory]
    [InlineData(2026, 7, 10)]
    [InlineData(2026, 8, 6)]
    [InlineData(2026, 8, 9)]
    public void DueDateFor_ShouldChargeNothingOnThePurchaseDates(
        int year,
        int month,
        int day
    )
    {
        ChargedOn(new DateOnly(year, month, day)).ShouldBe(0m);
    }

    [Fact]
    public void FirstDueDate_WhenPurchaseIsOnTheClosingDay_ShouldUseThatInvoice()
    {
        BillingCycle
            .FirstDueDate(new DateOnly(2026, 7, 20), ClosingDay, DueDay)
            .ShouldBe(new DateOnly(2026, 7, 25));
    }

    [Fact]
    public void FirstDueDate_WhenPurchaseIsAfterTheClosingDay_ShouldRollToTheNextInvoice()
    {
        BillingCycle
            .FirstDueDate(new DateOnly(2026, 7, 21), ClosingDay, DueDay)
            .ShouldBe(new DateOnly(2026, 8, 25));
    }

    [Fact]
    public void FirstDueDate_WhenDueDayPrecedesTheClosingDay_ShouldFallInTheFollowingMonth()
    {
        BillingCycle
            .FirstDueDate(new DateOnly(2026, 7, 10), closingDay: 28, dueDay: 5)
            .ShouldBe(new DateOnly(2026, 8, 5));
    }

    [Fact]
    public void FirstDueDate_WhenPurchaseIsAfterDecemberClosing_ShouldRollIntoTheNextYear()
    {
        BillingCycle
            .FirstDueDate(new DateOnly(2026, 12, 26), ClosingDay, DueDay)
            .ShouldBe(new DateOnly(2027, 1, 25));
    }

    [Fact]
    public void FirstDueDate_WhenDueDayExceedsTheMonthLength_ShouldClampToTheLastDay()
    {
        BillingCycle
            .FirstDueDate(new DateOnly(2026, 1, 15), closingDay: 31, dueDay: 31)
            .ShouldBe(new DateOnly(2026, 2, 28));
    }

    [Theory]
    [InlineData(1, 2026, 7, 31)]
    [InlineData(2, 2026, 8, 31)]
    [InlineData(3, 2026, 9, 30)]
    [InlineData(4, 2026, 10, 31)]
    public void DueDateFor_WhenDueDayIsTheLastOfTheMonth_ShouldReturnToItAfterAShorterMonth(
        int installment,
        int year,
        int month,
        int day
    )
    {
        BillingCycle
            .DueDateFor(new DateOnly(2026, 7, 10), ClosingDay, dueDay: 31, installment)
            .ShouldBe(new DateOnly(year, month, day));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DueDateFor_WhenInstallmentIsBelowOne_ShouldThrow(int installment)
    {
        var exception = Should.Throw<ArgumentOutOfRangeException>(() =>
            BillingCycle.DueDateFor(
                new DateOnly(2026, 7, 10),
                ClosingDay,
                DueDay,
                installment
            )
        );

        exception.ParamName.ShouldBe("installment");
    }
}
