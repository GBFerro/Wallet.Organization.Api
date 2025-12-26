namespace Wallet.Organization.Domain.Models.v1.AppSettings;

public class JwtConfig
{
    public string SecretKey { get; set; }

    public int ExpirationInMinutes { get; set; }

    public int RefreshTokenExpirationInDays { get; set; }

    public string Issuer { get; set; }

    public string Audience { get; set; }
}
