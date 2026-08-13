using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Models.v1.Settings;

namespace Wallet.Organization.Tests.Unit.Builders;

public static class JwtBuilders
{
    public const string Issuer = "wallet.tests";
    public const string Audience = "wallet.tests.client";
    public const string SecretKey =
        "a-signing-key-long-enough-for-hmac-sha256-in-tests";
    public const string OtherSecretKey =
        "a-different-signing-key-long-enough-for-hmac-sha256";
    public const int AccessTokenMinutes = 15;
    public const int RefreshTokenDays = 7;

    public static AppSettings Settings(
        string secretKey = SecretKey,
        string issuer = Issuer,
        string audience = Audience,
        int accessTokenMinutes = AccessTokenMinutes,
        int refreshTokenDays = RefreshTokenDays
    ) =>
        new()
        {
            JwtConfig = new JwtConfig
            {
                SecretKey = secretKey,
                Issuer = issuer,
                Audience = audience,
                ExpirationInMinutes = accessTokenMinutes,
                RefreshTokenExpirationInDays = refreshTokenDays,
            },
        };

    public static RefreshTokenSessionModel Session(
        Guid userId,
        Guid sessionId,
        string tokenHash,
        DateTime createdAt,
        DateTime? expiresAt = null,
        DateTime? consumedAt = null,
        DateTime? revokedAt = null
    ) =>
        RefreshTokenSessionModel.Restore(
            id: Guid.NewGuid(),
            userId: userId,
            sessionId: sessionId,
            tokenHash: tokenHash,
            createdAt: createdAt,
            expiresAt: expiresAt ?? createdAt.AddDays(RefreshTokenDays),
            consumedAt: consumedAt,
            revokedAt: revokedAt
        );

    public static UserModel User(
        string email = "ada@wallet.dev",
        string username = "ada"
    ) =>
        UserModel.Restore(
            id: Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            email: email,
            username: username,
            passwordHash: "PERSISTED-HASH",
            salt: "0A1B2CFF",
            role: Role.User,
            createdAt: new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc)
        );
}
