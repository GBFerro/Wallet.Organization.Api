using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Mapper.v1;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class UserDataSource(AppDbContext context) : DataSourceBase, IUserDataSource
{
    public async Task<UserModel?> FindUserByEmailAsync(
        string email,
        CancellationToken cancellationToken = default
    )
    {
        var entity = await context
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

        return entity is null ? null : UserMapper.ToDomain(entity);
    }

    public async Task<UserModel?> FindUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var entity = await context
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

        return entity is null ? null : UserMapper.ToDomain(entity);
    }

    public async Task<bool> UserExistsAsync(
        string email,
        CancellationToken cancellationToken = default
    ) => await context.Users.AnyAsync(u => u.Email == email, cancellationToken);

    public async Task<bool> UserExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    ) => await context.Users.AnyAsync(u => u.Id == userId, cancellationToken);
}
