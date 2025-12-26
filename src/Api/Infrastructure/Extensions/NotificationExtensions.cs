using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Interfaces.v1.Context;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class NotificationExtensions
{
    public static IServiceCollection AddContext(this IServiceCollection services)
    {
        services.AddScoped<INotificationContext, NotificationContext>();
        services.AddScoped<IUserContext, UserContext>();
        return services;
    }
}
