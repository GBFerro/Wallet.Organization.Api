using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Entities;

public sealed class Bank
{
    public Guid Id { get; set; }

    public Guid PaymentId { get; set; }

    public string Name { get; set; }

    public CardType Card { get; set; }

    public Payment Payment { get; set; }
}
