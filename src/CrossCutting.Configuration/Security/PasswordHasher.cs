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

    public string Hash(string password)
    {
        HashAlgorithmName hashAlgorithm = HashAlgorithmName.SHA512;

        var salt = GenerateSalt(_appSettings.Security.KeySize);

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            _appSettings.Security.Iterations,
            hashAlgorithm,
            _appSettings.Security.KeySize
        );

        return Convert.ToHexString(hash);
    }

    private static byte[] GenerateSalt(int keySize)
        => RandomNumberGenerator.GetBytes(keySize);
}
