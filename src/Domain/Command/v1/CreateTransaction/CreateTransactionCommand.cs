using MediatR;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public sealed partial record CreateTransactionCommand : IRequest<CreateTransactionResponse>
{
    public TransactionEnum Type { get; set; }

    public string Description { get; set; }

    public DateOnly Date { get; set; }

    public PaymentCommand Payment { get; set; }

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

        public string Name { get; set; }

        public CardEnum Card { get; set; }
    }
}
