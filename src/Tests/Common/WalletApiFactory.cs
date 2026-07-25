using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Wallet.Organization.Domain.Interfaces.v1.Context;

namespace Wallet.Organization.IntegrationTests.Fixtures;

/// <summary>
/// Sobe a API real em memória, apontando para um PostgreSQL efêmero
/// (Testcontainers). O IUserContext é substituído por um stub controlável
/// para simular usuário autenticado/anônimo sem depender do IdP real.
///
/// Requisito: o Program.cs da API precisa expor a classe Program, ex.:
///     public partial class Program { }
/// no final do arquivo.
/// </summary>
public sealed class WalletApiFactory
    : WebApplicationFactory<Program>,
        IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer =
        new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("wallet_tests")
            .WithUsername("wallet")
            .WithPassword("wallet")
            .Build();

    public TestUserContext UserContext { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("IntegrationTests");

        builder.ConfigureServices(services =>
        {
            // 1) Repõe o DbContext apontando para o container
            //    TODO: troque WalletDbContext pelo nome real do seu DbContext.
            services.RemoveAll<DbContextOptions<WalletDbContext>>();
            services.AddDbContext<WalletDbContext>(options =>
                options.UseNpgsql(_dbContainer.GetConnectionString())
            );

            // 2) Substitui o IUserContext por um stub controlável nos testes
            services.RemoveAll<IUserContext>();
            services.AddSingleton<IUserContext>(UserContext);
        });
    }

    public async ValueTask InitializeAsync()
    {
        await _dbContainer.StartAsync();

        // Aplica as migrations no banco efêmero
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WalletDbContext>();
        await db.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}

/// <summary>
/// Stub de IUserContext com estado mutável para os testes.
/// TODO: implemente os demais membros da interface real, se houver.
/// </summary>
public sealed class TestUserContext : IUserContext
{
    public bool IsAuthenticated { get; private set; }
    public Guid? UserId { get; private set; }

    public void AuthenticateAs(Guid userId)
    {
        IsAuthenticated = true;
        UserId = userId;
    }

    public void SignOut()
    {
        IsAuthenticated = false;
        UserId = null;
    }
}
