using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Domain.Models.v1;

public sealed class TransactionModelTest
{
    private static readonly Guid UserId = Guid.Parse(
        "11111111-1111-1111-1111-111111111111"
    );
    private static readonly DateOnly TransactionDate = new(2026, 3, 4);

    private static PaymentModel Payment() =>
        PaymentModel.Create(
            amount: 80m,
            frequency: RecurrenceType.OneTime,
            method: PaymentMethodType.Pix,
            currency: "BRL"
        );

    private static TransactionModel Create(PaymentModel payment) =>
        TransactionModel.Create(
            type: TransactionType.Expense,
            userId: UserId,
            description: "groceries",
            date: TransactionDate,
            payment: payment
        );

    [Fact]
    public void Create_WhenPaymentIsMissing_ShouldThrowPaymentRequired()
    {
        var exception = Should.Throw<ArgumentException>(() => Create(payment: null!));

        exception.ParamName.ShouldBe("payment");
        exception.Message.ShouldStartWith(ErrorCatalog.PaymentRequired);
    }

    [Fact]
    public void Create_WhenPaymentIsProvided_ShouldKeepIt()
    {
        var payment = Payment();

        Create(payment).Payment.ShouldBeSameAs(payment);
    }

    [Fact]
    public void SetPayment_WhenPaymentIsMissing_ShouldThrowPaymentRequired()
    {
        var transaction = Create(Payment());

        var exception = Should.Throw<ArgumentException>(() =>
            transaction.SetPayment(null!)
        );

        exception.ParamName.ShouldBe("payment");
    }

    [Fact]
    public void SetPayment_ShouldReplaceTheCurrentPayment()
    {
        var transaction = Create(Payment());
        var replacement = Payment();

        transaction.SetPayment(replacement);

        transaction.Payment.ShouldBeSameAs(replacement);
    }
}
