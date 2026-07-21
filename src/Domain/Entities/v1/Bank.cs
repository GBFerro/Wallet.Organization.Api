using System.ComponentModel.DataAnnotations;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Entities.v1;

public sealed class Bank
{
    [Key]
    public Guid Id { get; set; }

    public Guid PaymentId { get; set; }

    public string Name { get; set; }

    public CardType Card { get; set; }

    public Payment Payment { get; set; }
}
