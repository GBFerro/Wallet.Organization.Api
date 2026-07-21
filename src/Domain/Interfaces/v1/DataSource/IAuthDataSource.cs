using Wallet.Organization.Domain.Entities.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IAuthDataSource
{
    Task<bool> IsEmailRegisteredAsync(string email);

    Task<User> SignUpAsync(User user);

    Task<User> FindUserByEmailAsync(string email);
}
