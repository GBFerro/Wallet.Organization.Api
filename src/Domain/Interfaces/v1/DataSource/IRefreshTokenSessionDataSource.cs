using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IRefreshTokenSessionDataSource
{
    Task StartAsync(
        RefreshTokenSessionModel session,
        CancellationToken cancellationToken = default
    );

    Task<RefreshTokenSessionModel?> FindByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default
    );

    Task RotateAsync(
        RefreshTokenSessionModel consumed,
        RefreshTokenSessionModel issued,
        CancellationToken cancellationToken = default
    );

    Task RevokeFamilyAsync(
        Guid sessionId,
        DateTime revokedAt,
        CancellationToken cancellationToken = default
    );
}
