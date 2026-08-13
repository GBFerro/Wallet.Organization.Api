using System.Security.Cryptography;
using System.Text;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Services.v1.Security;

public static class RefreshTokenHasher
{
    // Refresh tokens are high-entropy already, so a plain digest is enough here;
    // this is storage protection, not password hashing.
    public static string Hash(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new ArgumentException(
                ErrorCatalog.AuthTokenRequired,
                nameof(refreshToken)
            );
        }

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken))
        );
    }
}
