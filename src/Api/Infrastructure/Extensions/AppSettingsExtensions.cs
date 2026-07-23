using Wallet.Organization.Domain.Models.v1.AppSettings;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class AppSettingsExtensions
{
    public static IServiceCollection AddAppSettings(
        this IServiceCollection services,
        AppSettings appSettings
    )
    {
        services.AddSingleton(appSettings);

        return services;
    }
}
