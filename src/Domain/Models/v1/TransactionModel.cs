using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class TransactionModel
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public TransactionType Type { get; private set; }
    public string Description { get; private set; } = null!;
    public DateOnly Date { get; private set; }
    public PaymentModel Payment { get; private set; }

    private TransactionModel(
        TransactionType type,
        Guid userId,
        string description,
        DateOnly date,
        PaymentModel payment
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
        PaymentModel payment
    )
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                ErrorCatalog.TransactionUserRequired,
                nameof(userId)
            );
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                ErrorCatalog.TransactionDescriptionRequired,
                nameof(description)
            );
        }

        if (payment is null)
        {
            throw new ArgumentException(ErrorCatalog.PaymentRequired, nameof(payment));
        }

        return new TransactionModel(type, userId, description.Trim(), date, payment);
    }

    public static TransactionModel Restore(
        Guid id,
        TransactionType type,
        Guid userId,
        string description,
        DateOnly date,
        PaymentModel payment
    )
    {
        var transaction = new TransactionModel(
            type,
            userId,
            description.Trim(),
            date,
            payment
        )
        {
            Id = id,
        };
        return transaction;
    }

    public void UpdateDetails(TransactionType type, string description, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException(
                ErrorCatalog.TransactionDescriptionRequired,
                nameof(description)
            );
        }

        Type = type;
        Description = description.Trim();
        Date = date;
    }

    public void SetPayment(PaymentModel payment) =>
        Payment =
            payment
            ?? throw new ArgumentException(
                ErrorCatalog.PaymentRequired,
                nameof(payment)
            );
}
