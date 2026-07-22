using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class BankModel
{
    public Guid Id { get; set; }

    public Guid PaymentId { get; set; }

    public string? Name { get; set; }

    public CardType Card { get; set; }
}
