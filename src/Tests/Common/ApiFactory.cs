using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// AppDbContext lives in the global namespace — no using needed.
// ReSharper disable once CheckNamespace
namespace Wallet.Organization.Tests.Common;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public ApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (context, config) =>
            {
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["DatabaseConnections:0:DatabaseType"] = "Postgres",
                        ["DatabaseConnections:0:ConnectionName"] = "Transaction",
                        ["DatabaseConnections:0:ConnectionString"] = _connectionString,
                        ["JwtConfig:Issuer"] = "https://localhost:5000/",
                        ["JwtConfig:Audience"] = "https://localhost:5000/",
                        ["JwtConfig:SecretKey"] =
                            "Test-Secret-Key-For-Integration-Tests-Must-Be-Long-Enough",
                        ["JwtConfig:ExpirationInMinutes"] = "60",
                        ["JwtConfig:RefreshTokenExpirationInDays"] = "7",
                        ["Security:Iterations"] = "350000",
                        ["Security:KeySize"] = "64",
                    }
                );
            }
        );

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<AppDbContext>)
            );
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            var contextDescriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(AppDbContext)
            );
            if (contextDescriptor is not null)
            {
                services.Remove(contextDescriptor);
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_connectionString)
            );
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }
}
