using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Builders;

internal static class ForecastBuilders
{
    public static TransactionModel Transaction(
        DateOnly date,
        decimal amount,
        TransactionType type = TransactionType.Expense,
        PaymentMethodType method = PaymentMethodType.Pix,
        RecurrenceType frequency = RecurrenceType.OneTime,
        int? installment = null,
        string description = "test entry"
    ) =>
        TransactionModel.Restore(
            id: Guid.NewGuid(),
            type: type,
            userId: Guid.NewGuid(),
            description: description,
            date: date,
            payment: PaymentModel.Restore(
                id: Guid.NewGuid(),
                amount: amount,
                frequency: frequency,
                method: method,
                currency: "BRL",
                installment: installment,
                bankInfo: null
            )
        );

    public static TransactionModel Income(
        DateOnly date,
        decimal amount,
        PaymentMethodType method = PaymentMethodType.Pix,
        RecurrenceType frequency = RecurrenceType.OneTime,
        int? installment = null
    ) =>
        Transaction(
            date,
            amount,
            TransactionType.Income,
            method,
            frequency,
            installment
        );

    public static TransactionModel Expense(
        DateOnly date,
        decimal amount,
        PaymentMethodType method = PaymentMethodType.Pix,
        RecurrenceType frequency = RecurrenceType.OneTime,
        int? installment = null
    ) =>
        Transaction(
            date,
            amount,
            TransactionType.Expense,
            method,
            frequency,
            installment
        );
}
