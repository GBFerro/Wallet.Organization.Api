using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Wallet.Organization.Tests.Common;

/// <summary>
///     Lightweight WAF that swaps the production Postgres <see cref="AppDbContext"/>
///     registration for an in-memory provider. Useful for unit-style smoke tests
///     that do not require a real DB (DI wiring, configuration, controllers).
///
///     This factory DOES NOT touch Docker and DOES NOT apply the production
///     schema. Real integration tests that need DB assertions must use
///     <see cref="ApiFactory"/> with <see cref="PostgresFixture"/>.
/// </summary>
public sealed class InMemoryApiFactory : WebApplicationFactory<Program>
{
    private static int _databaseCounter;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (_, config) =>
            {
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        // AddDatabase filters on DatabaseType == "Postgres", so the
                        // value MUST be "Postgres" even though the DbContext
                        // registration is replaced with UseInMemoryDatabase below.
                        ["DatabaseConnections:0:DatabaseType"] = "Postgres",
                        ["DatabaseConnections:0:ConnectionName"] = "Transaction",
                        ["DatabaseConnections:0:ConnectionString"] =
                            "Host=ignored;Database=ignored;Username=ignored;Password=ignored",
                        ["JwtConfig:Issuer"] = "https://localhost:5000/",
                        ["JwtConfig:Audience"] = "https://localhost:5000/",
                        ["JwtConfig:SecretKey"] =
                            "Test-Secret-Key-For-Integration-Tests-Must-Be-Long-Enough",
                        ["JwtConfig:ExpirationInMinutes"] = "60",
                        ["JwtConfig:RefreshTokenExpirationInDays"] = "7",
                        ["Security:Iterations"] = "350000",
                        ["Security:KeySize"] = "64",
                    }!
                );
            }
        );

        builder.ConfigureServices(services =>
        {
            // Remove the production DbContext / DbContextOptions registrations
            // and replace with a unique in-memory database.
            var optionsDescriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<AppDbContext>)
            );
            if (optionsDescriptor is not null)
            {
                services.Remove(optionsDescriptor);
            }

            var contextDescriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(AppDbContext)
            );
            if (contextDescriptor is not null)
            {
                services.Remove(contextDescriptor);
            }

            var databaseName =
                $"InMemoryDb-{Interlocked.Increment(ref _databaseCounter)}";
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(databaseName)
            );
        });
    }
}
