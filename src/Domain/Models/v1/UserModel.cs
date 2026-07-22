using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class UserModel
{
    public Guid Id { get; set; }

    public string? Email { get; set; }

    public string? PasswordHash { get; set; }

    public string? Username { get; set; }

    public Role Role { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Salt { get; set; }
}
