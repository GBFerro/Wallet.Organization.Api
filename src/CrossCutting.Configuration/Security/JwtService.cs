using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Models.v1.Settings;
using Wallet.Organization.Domain.Shared.v1.Constants;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.CrossCutting.Configuration.Security;

public class JwtService(AppSettings appSettings) : IJwtService
{
    private JwtConfig Config => appSettings!.JwtConfig!;

    public AuthTokens Issue(UserModel user, Guid sessionId)
    {
        var session = sessionId.ToString();

        var accessToken = WriteToken(
            [
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(CustomClaimTypes.SessionId, session),
            ],
            TokenTypes.Access,
            TimeSpan.FromMinutes(Config.ExpirationInMinutes)
        );

        var refreshToken = WriteToken(
            [
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(CustomClaimTypes.SessionId, session),
            ],
            TokenTypes.Refresh,
            TimeSpan.FromDays(Config.RefreshTokenExpirationInDays)
        );

        return AuthTokens.Create(accessToken, refreshToken);
    }

    public RefreshTokenPrincipal? ValidateRefreshToken(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        try
        {
            new JwtSecurityTokenHandler().ValidateToken(
                refreshToken,
                RefreshValidationParameters(),
                out var validatedToken
            );

            return validatedToken is JwtSecurityToken jwtToken
                ? ToPrincipal(jwtToken)
                : null;
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private string WriteToken(
        IEnumerable<Claim> claims,
        string tokenType,
        TimeSpan lifetime
    )
    {
        var handler = new JwtSecurityTokenHandler();

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.Add(lifetime),
            TokenType = tokenType,
            Issuer = Config.Issuer,
            Audience = Config.Audience,
            SigningCredentials = new SigningCredentials(
                SigningKey(),
                SecurityAlgorithms.HmacSha256Signature
            ),
        };

        return handler.WriteToken(handler.CreateToken(descriptor));
    }

    private TokenValidationParameters RefreshValidationParameters() =>
        new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Config.Issuer,
            ValidAudience = Config.Audience,
            IssuerSigningKey = SigningKey(),
            ClockSkew = TimeSpan.Zero,
            ValidTypes = [TokenTypes.Refresh],
        };

    private SymmetricSecurityKey SigningKey() =>
        new(Encoding.UTF8.GetBytes(Config.SecretKey!));

    private static RefreshTokenPrincipal? ToPrincipal(JwtSecurityToken token)
    {
        var email = PayloadClaim(token, JwtRegisteredClaimNames.Email);

        return
            !string.IsNullOrWhiteSpace(email)
            && Guid.TryParse(
                PayloadClaim(token, CustomClaimTypes.SessionId),
                out var sessionId
            )
            ? new RefreshTokenPrincipal(email, sessionId)
            : null;
    }

    private static string? PayloadClaim(JwtSecurityToken token, string type) =>
        token
            .Claims.FirstOrDefault(claim =>
                string.Equals(claim.Type, type, StringComparison.OrdinalIgnoreCase)
            )
            ?.Value;
}
