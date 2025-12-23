using System.ComponentModel.DataAnnotations;

namespace Wallet.Organization.Domain.Entities.v1;

public class User
{
    public User(string email, string passwordHash)
    {
        Id = Guid.NewGuid();
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = DateTime.UtcNow;
    }

    [Key]
    public Guid Id { get; private set; }

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public IEnumerable<Transaction> Transactions { get; set; }
}
