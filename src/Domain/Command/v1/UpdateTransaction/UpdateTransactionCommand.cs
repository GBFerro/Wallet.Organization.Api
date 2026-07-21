using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using static Wallet.Organization.Domain.Command.v1.CreateTransaction.CreateTransactionCommand;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public sealed partial class UpdateTransactionCommand
    : IResultRequest<UpdateTransactionResponse>
{
    public Guid Id { get; set; }

    public required string Description { get; set; }

    public TransactionType Type { get; set; }

    public DateOnly Date { get; set; }

    public required PaymentCommand Payment { get; set; }

    public sealed class PaymentCommand
    {
        public decimal Amount { get; set; }

        public string Currency { get; set; } = "BRL";

        public PaymentMethodType Method { get; set; }

        public required BankCommand BankInfo { get; set; }
    }

    public sealed class BankInfoCommand
    {
        public required string Name { get; set; }

        public CardType Card { get; set; }
    }
}
