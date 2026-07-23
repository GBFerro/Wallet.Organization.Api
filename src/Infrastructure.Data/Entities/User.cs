using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Infrastructure.Data.Entities;

public sealed class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Username { get; set; } = null!;

    public Role Role { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Salt { get; set; } = null!;

    public ICollection<Transaction> Transactions { get; set; } = [];
}
