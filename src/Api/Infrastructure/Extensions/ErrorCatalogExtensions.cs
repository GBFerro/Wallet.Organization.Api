using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class ErrorCatalogExtensions
{
    public static IServiceCollection AddErrorCatalog(this IServiceCollection services)
    {
        services.AddSingleton<IErrorMessageProvider>(_ => new ErrorMessageProvider(
            "catalog.pt-br.json"
        ));

        return services;
    }
}
