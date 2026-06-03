using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public class RefreshTokenHandler(
    IAuthDataSource authDataSource,
    IJwtService jwtService,
    IUserContext userContext
) : IResultHandler<RefreshTokenCommand, RefreshTokenResponse>
{
    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken
    )
    {
        var claimsFromToken = jwtService.ValidateRefreshToken(request.RefreshToken);
        if (claimsFromToken is { Count: 0, Keys.Count: 0 })
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Unauthorized(ErrorCatalog.AuthInvalidRefreshToken)
            );
        }

        var user = await authDataSource.FindUserByEmailAsync(
            claimsFromToken["email"].Value
        );

        if (user is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Unauthorized(ErrorCatalog.AuthUserNotFound)
            );
        }

        var accessClaims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("sessionId", claimsFromToken["sessionId"].Value.ToString()),
        };

        var refreshClaims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("sessionId", claimsFromToken["sessionId"].Value.ToString()),
        };

        var newAccessToken = jwtService.GenerateAccessToken(accessClaims);
        var newRefreshToken = jwtService.GenerateRefreshToken(refreshClaims);

        return Result<RefreshTokenResponse>.Success(
            new RefreshTokenResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                Email = "",
                Username = "",
            }
        );
    }
}
