using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1.Forecast;

public readonly record struct ProjectedEntryModel(
    DateOnly Date,
    TransactionType Type,
    PaymentMethodType Method,
    decimal Amount
)
{
    public decimal SignedAmount => Type == TransactionType.Income ? Amount : -Amount;

    public static ProjectedEntryModel From(
        TransactionModel transaction,
        DateOnly date
    ) =>
        new(
            date,
            transaction.Type,
            transaction.Payment.Method,
            transaction.Payment.Amount
        );
}
