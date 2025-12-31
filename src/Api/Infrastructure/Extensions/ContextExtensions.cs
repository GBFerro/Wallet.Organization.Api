using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.Context;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class ContextExtensions
{
    public static IServiceCollection AddContext(this IServiceCollection services)
    {
        // Removed NotificationContext registration
        services.AddScoped<IUserContext, UserContext>();
        return services;
    }
}
