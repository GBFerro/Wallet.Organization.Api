using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class ErrorCatalogExtensions
{
    public static IServiceCollection AddErrorCatalog(this IServiceCollection services)
    {
        var catalogs = ErrorCatalogLoader.LoadEmbeddedCatalogs();
        services.AddSingleton<IErrorMessageProvider>(_ => new ErrorMessageProvider(
            catalogs
        ));

        return services;
    }
}
