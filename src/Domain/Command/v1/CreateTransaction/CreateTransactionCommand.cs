using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public sealed partial record CreateTransactionCommand
    : IResultRequest<CreateTransactionResponse>
{
    public TransactionEnum Type { get; set; }

    public required string Description { get; set; }

    public DateOnly Date { get; set; }

    public required PaymentCommand Payment { get; set; }

    public sealed class PaymentCommand
    {
        public decimal Amount { get; set; }

        public string Currency { get; set; } = "BRL";

        public RecurrenceEnum Frequency { get; set; }

        public int? Installment { get; set; }

        public PaymentMethodEnum Method { get; set; }
        public BankCommand? BankInfo { get; set; }
    }

    public sealed class BankCommand
    {
        public required string Name { get; set; }

        public CardEnum Card { get; set; }
    }
}
