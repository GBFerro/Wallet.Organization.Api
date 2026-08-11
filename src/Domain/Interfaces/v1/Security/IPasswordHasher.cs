namespace Wallet.Organization.Domain.Interfaces.v1.Security;

public interface IPasswordHasher
{
    (string Hash, string Salt) Hash(string password);

    bool VerifyPassword(string password, string passwordHashed, string salt);
}
