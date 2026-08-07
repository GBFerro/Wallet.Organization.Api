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

    public static ProjectedEntryModel From(TransactionModel transaction, DateOnly date)
    {
        var payment =
            transaction.Payment
            ?? throw new InvalidOperationException(
                $"Transação {transaction.Id} sem Payment carregado — falta Include no DataSource."
            );

        return new ProjectedEntryModel(
            date,
            transaction.Type,
            payment.Method,
            payment.Amount
        );
    }
}
