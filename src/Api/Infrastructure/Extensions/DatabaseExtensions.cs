using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Models.v1.AppSettings;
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
            ?.DatabaseConnections.FirstOrDefault(x =>
                x.DatabaseType.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
            )
            ?.ConnectionString;

        if (string.IsNullOrWhiteSpace(postgresConn))
        {
            throw new InvalidOperationException(
                "Postgres connection string not found in AppSettings."
            );
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(postgresConn));

        return services;
    }
}
