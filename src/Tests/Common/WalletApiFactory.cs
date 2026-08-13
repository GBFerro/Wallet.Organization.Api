using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Wallet.Organization.Api;
using Wallet.Organization.Infrastructure.Data.Context;

namespace Wallet.Organization.Tests.Common;

public sealed class WalletApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("wallet_tests")
        .WithUsername("wallet")
        .WithPassword("wallet")
        .Build();

    public string ConnectionString => _database.GetConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("IntegrationTests");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_database.GetConnectionString())
            );
        });
    }

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        await UseDbAsync(db => db.Database.MigrateAsync());
    }

    public override async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }

    public async Task ResetAsync() =>
        await UseDbAsync(db =>
            db.Database.ExecuteSqlRawAsync(
                """
                TRUNCATE "Users", "Transactions", "RefreshTokenSessions"
                RESTART IDENTITY CASCADE;
                """
            )
        );

    public async Task UseDbAsync(Func<AppDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await action(db);
    }

    public async Task<TResult> QueryAsync<TResult>(
        Func<AppDbContext, Task<TResult>> query
    )
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await query(db);
    }
}
