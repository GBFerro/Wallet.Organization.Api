using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IAuthDataSource
{
    Task<bool> IsEmailRegisteredAsync(
        string email,
        CancellationToken cancellationToken = default
    );

    Task<UserModel> SignUpAsync(
        UserModel user,
        CancellationToken cancellationToken = default
    );

    Task<UserModel?> FindUserByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    );
}
