using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class AuthDataSource : DataSourceBase, IAuthDataSource
{
    private readonly AppDbContext _context;

    public AuthDataSource(
        AppDbContext appContext,
        INotificationContext notificationContext
    ) : base(notificationContext)
    {
        _context = appContext;
    }

    public async Task<bool> IsEmailRegisteredAsync(string email) => await ExecuteAsync(
        () => _context.Users.AnyAsync(x => x.Email == email)
    );

    public async Task<User> SignUpAsync(User user)
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await _context.Users
                .AddAsync(user);

            await _context.SaveChangesAsync();

            return entry.Entity;
        });

    }

    public async Task<User> FindUserByEmail(string email)
    {
        return await ExecuteAsync(
            () => _context.Users.SingleOrDefaultAsync(u => u.Email.Equals(email))
        );
    }
}
