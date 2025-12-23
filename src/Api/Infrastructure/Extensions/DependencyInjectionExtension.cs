using Wallet.Organization.CrossCutting.Configuration.Security;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class DependencyInjectionExtension
{
    public static IServiceCollection AddDependencyInjection(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        return services;
    }
}
