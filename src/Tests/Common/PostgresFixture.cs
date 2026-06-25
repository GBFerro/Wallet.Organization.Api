using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using Testcontainers.PostgreSql;

namespace Wallet.Organization.Tests.Common;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer? _container;

    /// <summary>
    /// True when Docker is reachable and the Postgres container started successfully.
    /// Integration tests should <see cref="Skip.IfNot"/> on this flag and gracefully skip.
    /// </summary>
    public bool IsAvailable { get; private set; }

    public string? ConnectionString { get; private set; }

    public PostgresFixture()
    {
        try
        {
            _container = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .WithName($"wallet-org-tests-{Guid.NewGuid():N}")
                .WithDatabase("wallet_org_tests")
                .WithUsername("postgres")
                .WithPassword("postgres")
                .Build();
        }
        catch (Exception ex) when (IsDockerUnreachable(ex))
        {
            _container = null;
            IsAvailable = false;
        }
    }

    public async Task InitializeAsync()
    {
        if (_container is null)
        {
            IsAvailable = false;
            return;
        }

        try
        {
            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
            IsAvailable = true;
        }
        catch (Exception ex) when (IsDockerUnreachable(ex))
        {
            IsAvailable = false;
            ConnectionString = null;
        }
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    private static bool IsDockerUnreachable(Exception ex)
    {
        // Testcontainers throws ArgumentException with messages like
        // "Docker is either not running or misconfigured..." when it cannot
        // reach the Docker daemon. Match on the parameter name and the substring
        // without depending on a private type.
        if (ex is ArgumentException argEx)
        {
            var message = argEx.Message ?? string.Empty;
            if (
                argEx.ParamName == "DockerEndpointAuthConfig"
                || message.Contains(
                    "Docker is either not running",
                    StringComparison.OrdinalIgnoreCase
                )
                || message.Contains(
                    "DockerEndpoint",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return true;
            }
        }
        return ex.InnerException is not null && IsDockerUnreachable(ex.InnerException);
    }
}
