using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class UserModel
{
    public Guid Id { get; private set; }

    public string Email { get; private set; } = null!;

    public string Username { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public string Salt { get; private set; } = null!;

    public Role Role { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private UserModel(
        string email,
        string username,
        string passwordHash,
        string salt,
        Role role
    )
    {
        Id = Guid.NewGuid();
        Email = email;
        Username = username;
        PasswordHash = passwordHash;
        Salt = salt;
        Role = role;
        CreatedAt = DateTime.UtcNow;
    }

    public static UserModel Create(
        string email,
        string username,
        string passwordHash,
        string salt,
        Role role
    )
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email é obrigatório.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username é obrigatório.", nameof(username));
        }

        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrWhiteSpace(salt))
        {
            throw new ArgumentException("Credenciais inválidas.", nameof(passwordHash));
        }

        return new UserModel(email.Trim(), username.Trim(), passwordHash, salt, role);
    }

    public void UpdateProfile(string username, string email)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username é obrigatório.", nameof(username));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email é obrigatório.", nameof(email));
        }

        Username = username.Trim();
        Email = email.Trim();
    }

    public void ChangePassword(string passwordHash, string salt)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || string.IsNullOrWhiteSpace(salt))
        {
            throw new ArgumentException("Credenciais inválidas.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
        Salt = salt;
    }
}
