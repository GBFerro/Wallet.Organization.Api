using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IUserDataSource
{
    Task<bool> UserExistsAsync(
        string email,
        CancellationToken cancellationToken = default
    );

    Task<bool> UserExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task<UserModel?> FindUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task<UserModel?> FindUserByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    );
}
