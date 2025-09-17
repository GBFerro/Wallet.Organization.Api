using MediatR;
using Wallet.Organization.Domain.Enum.v1;
using static Wallet.Organization.Domain.Command.v1.CreateTransaction.CreateTransactionCommand;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public sealed partial class UpdateTransactionCommand : IRequest<Unit>
{
    public Guid Id { get; set; }

    public string Description { get; set; }

    public TransactionEnum Type { get; set; }

    public DateOnly Date { get; set; }

    public PaymentCommand Payment { get; set; }
    public sealed class PaymentCommand
    {
        public decimal Amount { get; set; }

        public string Currency { get; set; } = "BRL";

        public PaymentMethodEnum Method { get; set; }

        public BankCommand BankInfo { get; set; }
    }
    public sealed class BankInfoCommand
    {
        public string Name { get; set; }

        public CardEnum Card { get; set; }
    }
}
