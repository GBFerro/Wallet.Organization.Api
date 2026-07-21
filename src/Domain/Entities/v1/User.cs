using System.ComponentModel.DataAnnotations;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Entities.v1;

public sealed class User
{
    [Key]
    public Guid Id { get; set; }

    public string Email { get; set; }

    public string PasswordHash { get; set; }

    public string Username { get; set; }

    public Role Role { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Salt { get; set; }

    public ICollection<Transaction> Transactions { get; set; }
}
