using Wallet.Organization.Domain.Entities;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IUserDataSource
{
    Task<bool> UserExistsAsync(string email);

    Task<bool> UserExistsAsync(Guid userId);

    Task<User?> FindUserByIdAsync(Guid userId);

    Task<User?> FindUserByEmailAsync(string email);
}
