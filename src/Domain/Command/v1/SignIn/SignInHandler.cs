using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInHandler(
    IAuthDataSource authDataSource,
    IPasswordHasher passwordHasher,
    IJwtService jwtService
) : IResultHandler<SignInCommand, SignInResponse>
{
    public async Task<Result<SignInResponse>?> Handle(
        SignInCommand request,
        CancellationToken cancellationToken
    )
    {
        var userResult = await authDataSource.FindUserByEmailAsync(request.Email);

        if (userResult is not User)
        {
            return Result<SignInResponse>.Failure(
                Error.BadRequest(ErrorCatalog.AuthUserNotRegistered)
            );
        }

        if (
            !passwordHasher.VerifyPassword(
                request.Password,
                userResult.PasswordHash,
                Convert.FromHexString(userResult.Salt)
            )
        )
        {
            return Result<SignInResponse>.Failure(
                Error.BadRequest(ErrorCatalog.AuthInvalidCredentials)
            );
        }

        var sessionId = Guid.NewGuid().ToString();
        var accessClaims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Email, request.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, userResult.Role.ToString()),
            new(ClaimTypes.NameIdentifier, userResult.Id.ToString()),
            new("sessionId", sessionId),
        };

        var refreshClaims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Email, request.Email),
            new("sessionId", sessionId),
        };

        var accessToken = jwtService.GenerateAccessToken(accessClaims);
        var refreshToken = jwtService.GenerateRefreshToken(refreshClaims);

        return Result<SignInResponse>.Success(
            new SignInResponse()
            {
                Email = userResult.Email,
                Username = userResult.Username,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
            }
        );
    }
}
