using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Configuration;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var appSettings = configuration.Get<AppSettings>();

        var postgresConn = appSettings.DatabaseConnections
            .FirstOrDefault(x => x.DatabaseType == "Postgres")
            ?.ConnectionString;

        if (string.IsNullOrWhiteSpace(postgresConn))
            throw new ApplicationException("Postgres connection string not found in AppSettings.");

        services.AddDbContextPool<AppDbContext>(options =>
            options.UseNpgsql(postgresConn));

        return services;
    }
}