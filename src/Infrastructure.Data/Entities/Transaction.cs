using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Infrastructure.Data.Entities;

public sealed class Transaction
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? PaymentId { get; set; }
    public TransactionType Type { get; set; }
    public string Description { get; set; } = null!;
    public DateOnly Date { get; set; }

    public Payment? Payment { get; set; }
    public User? User { get; }
}
