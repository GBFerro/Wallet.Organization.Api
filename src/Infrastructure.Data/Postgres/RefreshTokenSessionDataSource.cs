using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Mapper.v1;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class RefreshTokenSessionDataSource(AppDbContext context)
    : DataSourceBase,
        IRefreshTokenSessionDataSource
{
    public async Task StartAsync(
        RefreshTokenSessionModel session,
        CancellationToken cancellationToken = default
    )
    {
        await context.RefreshTokenSessions.AddAsync(
            RefreshTokenSessionMapper.ToEntity(session),
            cancellationToken
        );

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RefreshTokenSessionModel?> FindByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default
    )
    {
        var entity = await context
            .RefreshTokenSessions.AsNoTracking()
            .SingleOrDefaultAsync(s => s.TokenHash == tokenHash, cancellationToken);

        return entity is null ? null : RefreshTokenSessionMapper.ToDomain(entity);
    }

    // Consuming the old row and storing the new one share a SaveChangesAsync so a
    // crash cannot leave a session with no live refresh token.
    public async Task RotateAsync(
        RefreshTokenSessionModel consumed,
        RefreshTokenSessionModel issued,
        CancellationToken cancellationToken = default
    )
    {
        var entity = await context.RefreshTokenSessions.SingleOrDefaultAsync(
            s => s.Id == consumed.Id,
            cancellationToken
        );

        if (entity is null)
        {
            return;
        }

        entity.ConsumedAt = consumed.ConsumedAt;

        await context.RefreshTokenSessions.AddAsync(
            RefreshTokenSessionMapper.ToEntity(issued),
            cancellationToken
        );

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeFamilyAsync(
        Guid sessionId,
        DateTime revokedAt,
        CancellationToken cancellationToken = default
    ) =>
        await context
            .RefreshTokenSessions.Where(s =>
                s.SessionId == sessionId && s.RevokedAt == null
            )
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(s => s.RevokedAt, revokedAt),
                cancellationToken
            );
}
