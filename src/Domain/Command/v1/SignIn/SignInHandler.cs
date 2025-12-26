using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1.AppSettings;

namespace Wallet.Organization.Domain.Command.v1.SignIn;
public class SignInHandler : IRequestHandler<SignInCommand, SignInResponse?>
{
    private readonly AppSettings _appSettings;
    private readonly IAuthDataSource _authDataSource;
    private readonly IJwtService _jwtService;
    private readonly INotificationContext _notificationContext;
    private readonly IPasswordHasher _passwordHasher;

    public SignInHandler(
        AppSettings appSettings,
        IAuthDataSource authDataSource,
        INotificationContext notificationContext,
        IPasswordHasher passwordHasher,
        IJwtService jwtService
    )
    {
        _appSettings = appSettings;
        _authDataSource = authDataSource;
        _notificationContext = notificationContext;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
    }

    public async Task<SignInResponse?> Handle(SignInCommand request, CancellationToken cancellationToken)
    {
        var user = await _authDataSource.FindUserByEmail(request.Email);

        if (user is not User)
        {
            _notificationContext.AddError(
                Error.NotFound
            );
            return null;
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash, Convert.FromHexString(user.Salt)))
        {
            _notificationContext.AddError(
                Error.Unauthorized
            );
            return null;
        }

        var claims = new List<Claim> {
            new Claim(JwtRegisteredClaimNames.Email, request.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("sessionId", Guid.NewGuid().ToString())
        };

        var accessToken = _jwtService.GenerateAccessToken(claims);
        var refreshToken = _jwtService.GenerateRefreshToken();

        return new SignInResponse()
        {
            Email = user.Email,
            Username = user.Username,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
        };
    }
}
