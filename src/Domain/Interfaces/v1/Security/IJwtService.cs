using System.Security.Claims;

namespace Wallet.Organization.Domain.Interfaces.v1.Security;

public interface IJwtService
{
    string GenerateAccessToken(IEnumerable<Claim> claims);

    string GenerateRefreshToken(IEnumerable<Claim> claims);

    IDictionary<string, Claim> ValidateRefreshToken(string refreshToken);
}
