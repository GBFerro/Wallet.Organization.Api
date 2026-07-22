using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Entities;

public sealed class Transaction
{
    public Guid Id { get; private set; }

    public TransactionType Type { get; private set; }

    public Guid UserId { get; private set; }

    public string Description { get; private set; } = null!;

    public DateOnly Date { get; private set; }

    public Payment? Payment { get; private set; }

    public User? User { get; }

    public Transaction() { }
}
