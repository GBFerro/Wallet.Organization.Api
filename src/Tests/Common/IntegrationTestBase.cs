using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Models.v1.AppSettings;

namespace Wallet.Organization.Tests.Common;

[CollectionDefinition(nameof(IntegrationCollection))]
public sealed class IntegrationCollection : ICollectionFixture<PostgresFixture> { }

[Collection(nameof(IntegrationCollection))]
public abstract class IntegrationTestBase : IAsyncLifetime
{
    private static readonly string[] TruncateTables =
    {
        "Banks",
        "Payments",
        "Transactions",
        "Users",
    };

    protected PostgresFixture Postgres { get; }

    protected ApiFactory Factory { get; private set; } = null!;

    protected IntegrationTestBase(PostgresFixture postgres)
    {
        Postgres = postgres;
    }

    public virtual async Task InitializeAsync()
    {
        // Skip the rest of init when Docker is unavailable — the test itself
        // should call Skip.IfNot(Postgres.IsAvailable) at its start so xUnit
        // reports a clean skip rather than a connection failure.
        if (!Postgres.IsAvailable)
        {
            return;
        }

        Factory = new ApiFactory(Postgres.ConnectionString!);
        await Factory.InitializeDatabaseAsync();
        _ = Factory.CreateClient();
        await TruncateAsync();
    }

    public virtual async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }
    }

    protected HttpClient CreateClient() => Factory.CreateClient();

    protected HttpClient CreateAuthenticatedClient(
        Guid userId,
        RoleEnum role = RoleEnum.User
    )
    {
        var client = Factory.CreateClient();
        var settings = Factory.Services.GetRequiredService<AppSettings>();
        var jwt = new JwtTestHelper(settings);
        var token = jwt.MintAccessToken(userId, $"{userId}@test.local", role);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected IServiceScope NewScope() => Factory.Services.CreateScope();

    private async Task TruncateAsync()
    {
        await using var conn = new NpgsqlConnection(Postgres.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText =
            $"TRUNCATE {string.Join(", ", TruncateTables.Select(t => $"\"{t}\""))} RESTART IDENTITY CASCADE;";
        await cmd.ExecuteNonQueryAsync();
    }
}
