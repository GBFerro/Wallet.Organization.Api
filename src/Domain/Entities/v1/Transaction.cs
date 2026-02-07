using System.ComponentModel.DataAnnotations;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Entities.v1;

public sealed record Transaction
{
    [Key]
    public Guid Id { get; set; }

    public TransactionEnum Type { get; set; }

    public Guid UserId { get; set; }

    public required string Description { get; set; }

    public DateOnly Date { get; set; }

    public Payment? Payment { get; set; }

    public User? User { get; set; }
}
