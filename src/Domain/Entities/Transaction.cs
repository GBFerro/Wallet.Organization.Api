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

    private Transaction(
        TransactionType type,
        Guid userId,
        string description,
        DateOnly date,
        Payment? payment
    )
    {
        Id = Guid.NewGuid();
        Type = type;
        UserId = userId;
        Description = description;
        Date = date;
        Payment = payment;
    }

    public static Transaction Create(
        TransactionType type,
        Guid userId,
        string description,
        DateOnly date,
        Payment? payment
    )
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                "Description é obrigatória.",
                nameof(description)
            );
        }

        return new Transaction(type, userId, description, date, payment);
    }

    public void UpdateDetails(TransactionType type, string description, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                "Description é obrigatória.",
                nameof(description)
            );
        }

        Type = type;
        Description = description;
        Date = date;
    }
}
