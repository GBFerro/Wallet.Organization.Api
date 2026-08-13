using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Entities;

namespace Wallet.Organization.Infrastructure.Data.Mapper.v1;

public static class RefreshTokenSessionMapper
{
    public static RefreshTokenSession ToEntity(RefreshTokenSessionModel session) =>
        new()
        {
            Id = session.Id,
            UserId = session.UserId,
            SessionId = session.SessionId,
            TokenHash = session.TokenHash,
            CreatedAt = session.CreatedAt,
            ExpiresAt = session.ExpiresAt,
            ConsumedAt = session.ConsumedAt,
            RevokedAt = session.RevokedAt,
        };

    public static RefreshTokenSessionModel ToDomain(RefreshTokenSession e) =>
        RefreshTokenSessionModel.Restore(
            e.Id,
            e.UserId,
            e.SessionId,
            e.TokenHash,
            e.CreatedAt,
            e.ExpiresAt,
            e.ConsumedAt,
            e.RevokedAt
        );
}
