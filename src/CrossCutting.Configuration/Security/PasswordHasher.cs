using System.Security.Cryptography;
using System.Text;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1.AppSettings;

namespace Wallet.Organization.CrossCutting.Configuration.Security;

public class PasswordHasher : IPasswordHasher
{
    private readonly AppSettings _appSettings;

    public PasswordHasher(AppSettings appSettings)
    {
        _appSettings = appSettings;
    }

    public string Hash(string password, ref byte[] salt)
    {
        salt = GenerateSalt(_appSettings.Security.KeySize);
        return HashCode(password, salt);
    }

    private static byte[] GenerateSalt(int keySize) =>
        RandomNumberGenerator.GetBytes(keySize);

    public bool VerifyPassword(string password, string passwordHashed, byte[] salt)
    {
        var hash = HashCode(password, salt);
        return hash.Equals(passwordHashed);
    }

    private string HashCode(string password, byte[] salt)
    {
        HashAlgorithmName hashAlgorithm = HashAlgorithmName.SHA512;

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            _appSettings.Security.Iterations,
            hashAlgorithm,
            _appSettings.Security.KeySize
        );

        return Convert.ToHexString(hash);
    }
}
