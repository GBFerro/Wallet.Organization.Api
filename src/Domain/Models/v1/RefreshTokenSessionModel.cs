using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class RefreshTokenSessionModel
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid SessionId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public DateTime? ConsumedAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    private RefreshTokenSessionModel(
        Guid userId,
        Guid sessionId,
        string tokenHash,
        DateTime createdAt,
        DateTime expiresAt
    )
    {
        Id = Guid.NewGuid();
        UserId = userId;
        SessionId = sessionId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public static RefreshTokenSessionModel Create(
        Guid userId,
        Guid sessionId,
        string tokenHash,
        DateTime createdAt,
        DateTime expiresAt
    )
    {
        if (userId == Guid.Empty || sessionId == Guid.Empty)
        {
            throw new ArgumentException(ErrorCatalog.AuthUserIdMissing, nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException(
                ErrorCatalog.AuthTokenRequired,
                nameof(tokenHash)
            );
        }

        if (expiresAt <= createdAt)
        {
            throw new ArgumentException(
                ErrorCatalog.AuthInvalidRefreshToken,
                nameof(expiresAt)
            );
        }

        return new RefreshTokenSessionModel(
            userId,
            sessionId,
            tokenHash,
            createdAt,
            expiresAt
        );
    }

    public static RefreshTokenSessionModel Restore(
        Guid id,
        Guid userId,
        Guid sessionId,
        string tokenHash,
        DateTime createdAt,
        DateTime expiresAt,
        DateTime? consumedAt,
        DateTime? revokedAt
    ) =>
        new(userId, sessionId, tokenHash, createdAt, expiresAt)
        {
            Id = id,
            ConsumedAt = consumedAt,
            RevokedAt = revokedAt,
        };

    public bool IsConsumed => ConsumedAt is not null;

    public bool IsRevoked => RevokedAt is not null;

    public bool HasExpired(DateTime now) => ExpiresAt <= now;

    public bool IsActive(DateTime now) => !IsConsumed && !IsRevoked && !HasExpired(now);

    public void Consume(DateTime consumedAt)
    {
        if (IsConsumed)
        {
            throw new InvalidOperationException(ErrorCatalog.AuthInvalidRefreshToken);
        }

        ConsumedAt = consumedAt;
    }

    public void Revoke(DateTime revokedAt) => RevokedAt ??= revokedAt;
}
