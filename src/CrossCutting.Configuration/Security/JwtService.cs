using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1.Settings;

namespace Wallet.Organization.CrossCutting.Configuration.Security;

public class JwtService : IJwtService
{
    private readonly AppSettings _appSettings;

    public JwtService(AppSettings appSettings)
    {
        _appSettings = appSettings;
    }

    public string GenerateAccessToken(IEnumerable<Claim> claims)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var secret = Encoding.UTF8.GetBytes(_appSettings!.JwtConfig!.SecretKey!);

        var tokenConfig = new SecurityTokenDescriptor()
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(
                _appSettings.JwtConfig.ExpirationInMinutes
            ),
            TokenType = "ACCESS",
            Issuer = _appSettings.JwtConfig.Issuer,
            Audience = _appSettings.JwtConfig.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(secret),
                SecurityAlgorithms.HmacSha256Signature
            ),
        };

        var tokenCreated = tokenHandler.CreateToken(tokenConfig);
        return tokenHandler.WriteToken(tokenCreated);
    }

    public string GenerateRefreshToken(IEnumerable<Claim> claims)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var secret = Encoding.UTF8.GetBytes(_appSettings!.JwtConfig!.SecretKey!);

        var tokenConfig = new SecurityTokenDescriptor()
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddDays(
                _appSettings.JwtConfig.RefreshTokenExpirationInDays
            ),
            TokenType = "REFRESH",
            Issuer = _appSettings.JwtConfig.Issuer,
            Audience = _appSettings.JwtConfig.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(secret),
                SecurityAlgorithms.HmacSha256Signature
            ),
        };

        var tokenCreated = tokenHandler.CreateToken(tokenConfig);
        return tokenHandler.WriteToken(tokenCreated);
    }

    public IDictionary<string, Claim> ValidateRefreshToken(string refreshToken)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var secret = Encoding.UTF8.GetBytes(_appSettings!.JwtConfig!.SecretKey!);

        var principal = tokenHandler.ValidateToken(
            refreshToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _appSettings.JwtConfig.Issuer,
                ValidAudience = _appSettings.JwtConfig.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(secret),
                ClockSkew = TimeSpan.Zero,
            },
            out SecurityToken validatedToken
        );

        var jwtToken = validatedToken as JwtSecurityToken;

        if (principal is { Identity.IsAuthenticated: false })
        {
            return null!;
        }

        if (
            !jwtToken!.Header!.Typ.Equals("REFRESH", StringComparison.OrdinalIgnoreCase)
        )
        {
            return null!;
        }

        return jwtToken.Claims.ToDictionary(
            c => c.Type,
            StringComparer.OrdinalIgnoreCase
        );
    }
}
