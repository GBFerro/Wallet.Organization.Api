using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Shared.v1.Constants;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInHandler(
    IAuthDataSource authDataSource,
    IPasswordHasher passwordHasher,
    IJwtService jwtService
) : IResultHandler<SignInCommand, SignInResponse>
{
    public async Task<Result<SignInResponse>> Handle(
        SignInCommand request,
        CancellationToken cancellationToken
    )
    {
        var user = await authDataSource.FindUserByEmailAsync(
            request.Email,
            cancellationToken
        );

        if (user is null)
        {
            return Result<SignInResponse>.Failure(
                Error.Unauthorized(ErrorCatalog.AuthUserNotRegistered)
            );
        }

        if (
            !passwordHasher.VerifyPassword(
                request.Password,
                user.PasswordHash,
                Convert.FromHexString(user.Salt)
            )
        )
        {
            return Result<SignInResponse>.Failure(
                Error.Unauthorized(ErrorCatalog.AuthInvalidCredentials)
            );
        }

        var sessionId = Guid.NewGuid().ToString();

        var tokens = AuthTokens.Create(
            accessToken: jwtService.GenerateAccessToken(
                GetAccessClaims(user, sessionId)
            ),
            refreshToken: jwtService.GenerateRefreshToken(
                GetRefreshClaims(user, sessionId)
            )
        );

        return Result<SignInResponse>.Success(SignInResponse.From(user, tokens));
    }

    private static List<Claim> GetAccessClaims(UserModel user, string sessionId) =>
        [
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(CustomClaimTypes.SessionId, sessionId),
        ];

    private static List<Claim> GetRefreshClaims(UserModel user, string sessionId) =>
        [
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(CustomClaimTypes.SessionId, sessionId),
        ];
}
