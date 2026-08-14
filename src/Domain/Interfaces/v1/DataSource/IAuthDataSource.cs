using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IAuthDataSource
{
    Task<UserModel> SignUpAsync(
        UserModel user,
        CancellationToken cancellationToken = default
    );
}
