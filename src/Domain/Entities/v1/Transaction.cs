using System.ComponentModel.DataAnnotations;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Entities.v1;

public sealed record Transaction
{
    [Key]
    public Guid Id { get; set; }

    public Guid PaymentId { get; set; }

    public TransactionEnum Type { get; set; }

    public string Description { get; set; }

    public DateOnly Date { get; set; }

    public Payment Payment { get; set; }
}
