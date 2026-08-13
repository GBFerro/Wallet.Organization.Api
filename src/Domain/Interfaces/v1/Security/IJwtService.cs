using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Interfaces.v1.Security;

public interface IJwtService
{
    AuthTokens Issue(UserModel user, Guid sessionId);

    RefreshTokenPrincipal? ValidateRefreshToken(string refreshToken);
}
