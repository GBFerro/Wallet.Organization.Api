using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class TransactionModel
{
    public Guid Id { get; private set; }

    public TransactionType Type { get; private set; }

    public Guid UserId { get; private set; }

    public string Description { get; private set; } = null!;

    public DateOnly Date { get; private set; }

    public PaymentModel? Payment { get; private set; }

    public UserModel? User { get; }

    private TransactionModel(
        TransactionType type,
        Guid userId,
        string description,
        DateOnly date,
        PaymentModel? payment
    )
    {
        Id = Guid.NewGuid();
        Type = type;
        UserId = userId;
        Description = description;
        Date = date;
        Payment = payment;
    }

    public static TransactionModel Create(
        TransactionType type,
        Guid userId,
        string description,
        DateOnly date,
        PaymentModel? payment
    )
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                "Description é obrigatória.",
                nameof(description)
            );
        }

        return new TransactionModel(type, userId, description, date, payment);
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
