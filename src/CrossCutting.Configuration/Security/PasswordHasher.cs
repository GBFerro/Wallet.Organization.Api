using System.Security.Cryptography;
using System.Text;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1.Settings;

namespace Wallet.Organization.CrossCutting.Configuration.Security;

public class PasswordHasher(AppSettings appSettings) : IPasswordHasher
{
    public (string Hash, string Salt) Hash(string password)
    {
        var salt = GenerateSalt(appSettings!.Security!.KeySize);
        return (HashCode(password, salt), Convert.ToHexString(salt));
    }

    private static byte[] GenerateSalt(int keySize) =>
        RandomNumberGenerator.GetBytes(keySize);

    public bool VerifyPassword(string password, string passwordHashed, string salt)
    {
        var hash = HashCode(password, Convert.FromHexString(salt));
        return hash.Equals(passwordHashed, StringComparison.OrdinalIgnoreCase);
    }

    private string HashCode(string password, byte[] salt)
    {
        HashAlgorithmName hashAlgorithm = HashAlgorithmName.SHA512;

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            appSettings!.Security!.Iterations,
            hashAlgorithm,
            appSettings!.Security!.KeySize
        );

        return Convert.ToHexString(hash);
    }
}
