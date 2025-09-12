using MediatR;
using Wallet.Organization.Domain.Shared.v1;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public sealed partial class UpdateTransactionCommand : BaseInput, IRequest<Unit>
{
    public string Description { get; set; }
    public DateTime Date { get; set; }
    public string Type { get; set; }
    public PaymentCommand Payment { get; set; }
    public sealed class PaymentCommand
    {
        public Guid Id { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string Method { get; set; }
        public BankInfoCommand BankInfo { get; set; }
    }
    public sealed class BankInfoCommand
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Card { get; set; }
    }
}
