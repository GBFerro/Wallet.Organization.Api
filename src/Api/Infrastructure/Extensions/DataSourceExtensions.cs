using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Infrastructure.Data.Postgres;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class DataSourceExtensions
{
    public static IServiceCollection AddDataSources(this IServiceCollection services)
    {
        services.AddScoped<ITransactionDataSource, TransactionDataSource>();
        services.AddScoped<IForecastDataSource, ForecastDataSource>();
        services.AddScoped<IAuthDataSource, AuthDataSource>();
        services.AddScoped<
            IRefreshTokenSessionDataSource,
            RefreshTokenSessionDataSource
        >();

        return services;
    }
}
