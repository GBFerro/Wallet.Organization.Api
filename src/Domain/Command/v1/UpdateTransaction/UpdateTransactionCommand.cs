using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public sealed record UpdateTransactionCommand
    : IResultRequest<UpdateTransactionResponse>
{
    public Guid Id { get; set; }

    public TransactionType Type { get; init; }

    public required string Description { get; init; }

    public DateOnly Date { get; init; }

    public required PaymentCommand Payment { get; init; }

    public sealed class PaymentCommand
    {
        public decimal Amount { get; init; }

        public string Currency { get; init; } = "BRL";

        public RecurrenceType Frequency { get; init; }

        public int? Installment { get; init; }

        public PaymentMethodType Method { get; init; }

        public BankCommand? BankInfo { get; init; }
    }

    public sealed class BankCommand
    {
        public required string Name { get; init; }

        public CardType Card { get; init; }
    }
}
