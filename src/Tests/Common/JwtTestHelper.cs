using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Models.v1.AppSettings;

namespace Wallet.Organization.Tests.Common;

public sealed class JwtTestHelper
{
    private readonly JwtConfig _jwt;

    public JwtTestHelper(AppSettings appSettings)
    {
        _jwt = appSettings.JwtConfig;
    }

    public string MintAccessToken(
        Guid userId,
        string email,
        RoleEnum role,
        Guid? sessionId = null
    )
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Name, email),
            new(ClaimTypes.Role, role.ToString()),
        };

        if (sessionId.HasValue)
        {
            claims.Add(new Claim("sessionId", sessionId.Value.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(
                _jwt.ExpirationInMinutes > 0 ? _jwt.ExpirationInMinutes : 60
            ),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
