using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class AuthDataSource : DataSourceBase, IAuthDataSource
{
    private readonly AppDbContext _context;

    public AuthDataSource(AppDbContext appContext)
        : base()
    {
        _context = appContext;
    }

    public async Task<bool> IsEmailRegisteredAsync(string email) =>
        await ExecuteAsync(() => _context.Users.AnyAsync(x => x.Email == email));

    public async Task<User> SignUpAsync(User user)
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await _context.Users.AddAsync(user);

            await _context.SaveChangesAsync();

            return entry.Entity;
        });
    }

    public async Task<User> FindUserByEmailAsync(string email)
    {
        return await ExecuteAsync(() =>
            _context.Users.SingleOrDefaultAsync(u => u.Email.Equals(email))
        );
    }
}
