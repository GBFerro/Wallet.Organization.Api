using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public sealed partial record CreateTransactionCommand
    : IResultRequest<CreateTransactionResponse>
{
    public TransactionType Type { get; set; }

    public required string Description { get; set; }

    public DateOnly Date { get; set; }

    public required PaymentCommand Payment { get; set; }

    public sealed class PaymentCommand
    {
        public decimal Amount { get; set; }

        public string Currency { get; set; } = "BRL";

        public RecurrenceType Frequency { get; set; }

        public int? Installment { get; set; }

        public PaymentMethodType Method { get; set; }
        public BankCommand? BankInfo { get; set; }
    }

    public sealed class BankCommand
    {
        public required string Name { get; set; }

        public CardType Card { get; set; }
    }
}
