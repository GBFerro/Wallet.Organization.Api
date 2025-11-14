using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class NotificationExtensions
{
    public static IServiceCollection AddNotificationContext(this IServiceCollection services)
    {
        services.AddScoped<INotificationContext, NotificationContext>();
        return services;
    }
}