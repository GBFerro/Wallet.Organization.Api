using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInHandler : IResultHandler<SignInCommand, SignInResponse>
{
    private readonly IAuthDataSource _authDataSource;
    private readonly IJwtService _jwtService;
    private readonly IPasswordHasher _passwordHasher;

    public SignInHandler(
        IAuthDataSource authDataSource,
        IPasswordHasher passwordHasher,
        IJwtService jwtService
    )
    {
        _authDataSource = authDataSource;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
    }

    public async Task<Result<SignInResponse>?> Handle(
        SignInCommand request,
        CancellationToken cancellationToken
    )
    {
        var userResult = await _authDataSource.FindUserByEmailAsync(request.Email);

        if (userResult is not User)
        {
            return Result<SignInResponse>.Failure(
                Error.BadRequest(ErrorCatalog.AuthUserNotRegistered)
            );
        }

        if (
            !_passwordHasher.VerifyPassword(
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
            new Claim(JwtRegisteredClaimNames.Email, request.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, userResult.Role.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userResult.Id.ToString()),
            new Claim("sessionId", sessionId),
        };

        var refreshClaims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Email, request.Email),
            new Claim("sessionId", sessionId),
        };

        var accessToken = _jwtService.GenerateAccessToken(accessClaims);
        var refreshToken = _jwtService.GenerateRefreshToken(refreshClaims);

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
