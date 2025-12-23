namespace Wallet.Organization.Domain.Interfaces.v1.Security;

public interface IPasswordHasher
{
    string Hash(string password);
}
