using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Models.v1.Settings;
using Wallet.Organization.Infrastructure.Data.Context;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        AppSettings appSettings
    )
    {
        var postgresConn = appSettings
            ?.DatabaseConnections!.FirstOrDefault(x =>
                x.DatabaseType!.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
            )
            ?.ConnectionString;

        if (string.IsNullOrWhiteSpace(postgresConn))
        {
            throw new InvalidOperationException(
                ErrorCatalog.ConfigConnectionStringMissing
            );
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(postgresConn));

        return services;
    }
}
