using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Mapper.v1;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class AuthDataSource(AppDbContext context) : DataSourceBase, IAuthDataSource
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

    public async Task<bool> IsEmailRegisteredAsync(
        string email,
        CancellationToken cancellationToken = default
    ) => await context.Users.AnyAsync(x => x.Email == email, cancellationToken);

    public async Task<UserModel> SignUpAsync(
        UserModel user,
        CancellationToken cancellationToken = default
    )
    {
        var entity = UserMapper.ToEntity(user);

        await context.Users.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return UserMapper.ToDomain(entity);
    }
}
