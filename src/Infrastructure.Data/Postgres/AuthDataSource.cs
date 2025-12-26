using System.Net;
using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Infrastructure.Data.Postgres;
public class AuthDataSource : IAuthDataSource
{
    private readonly AppDbContext _context;
    private readonly INotificationContext _notificationContext;

    public AuthDataSource(
        AppDbContext appContext,
        INotificationContext notificationContext
    )
    {
        _context = appContext;
        _notificationContext = notificationContext;
    }

    public async Task<bool> IsEmailRegisteredAsync(string email)
    {
        try
        {
            return await _context.Users.AnyAsync(x => x.Email == email);
        }
        catch (Exception)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred in the database"));
            throw;
        }
    }

    public async Task<User> SignUpAsync(User user)
    {
        try
        {
            var entry = await _context.Users
                .AddAsync(user);

            await _context.SaveChangesAsync();

            return entry.Entity;
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred in the database"));
            throw;
        }
    }

    public async Task<User> FindUserByEmail(string email)
    {
        try
        {
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.Email.Equals(email));

            return user;
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred in the database"));
            throw;
        }
    }
}
