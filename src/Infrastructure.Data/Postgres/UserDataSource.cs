using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class UserDataSource(AppDbContext dbContext) : DataSourceBase, IUserDataSource
{
    public async Task<User?> FindUserByEmailAsync(string email)
    {
        return await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> FindUserByIdAsync(Guid userId)
    {
        return await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task<bool> UserExistsAsync(string email)
    {
        return await dbContext.Users.AnyAsync(u => u.Email == email);
    }

    public async Task<bool> UserExistsAsync(Guid userId)
    {
        return await dbContext.Users.AnyAsync(u => u.Id == userId);
    }
}
