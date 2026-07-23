using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Infrastructure.Data.Entities;

public sealed class Bank
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public string Name { get; set; } = null!;
    public CardType Card { get; set; }

    public Payment? Payment { get; set; }
}
