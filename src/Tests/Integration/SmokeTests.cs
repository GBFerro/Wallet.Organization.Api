using System.Net;
using FluentAssertions;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration;

/// <summary>
///     Boots a real Postgres-backed API and verifies the Swagger endpoint responds.
///     Skipped automatically when Docker is unreachable.
/// </summary>
public sealed class SwaggerSmokeTests : IntegrationTestBase
{
    public SwaggerSmokeTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task SwaggerEndpoint_ShouldRespond_WithSuccessOrRedirect()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        var client = CreateClient();

        var response = await client.GetAsync("/swagger/index.html");

        ((int)response.StatusCode)
            .Should()
            .BeOneOf(
                (int)HttpStatusCode.OK,
                (int)HttpStatusCode.Moved,
                (int)HttpStatusCode.Redirect,
                (int)HttpStatusCode.PermanentRedirect
            );
    }
}

/// <summary>
///     Pure unit smoke: validates the WAF can construct using an in-memory provider
///     so the test suite is green even when Docker is not available.
///     Real integration coverage lives in <see cref="SwaggerSmokeTests"/> and the
///     per-operation tests in Phase 3–5.
/// </summary>
public sealed class InMemoryWafSmokeTests
{
    [Fact]
    public void ApiFactory_WithInMemoryProvider_ShouldConstruct()
    {
        var factory = new InMemoryApiFactory();

        // Touch Services to force host build WITHOUT going through CreateClient().
        var services = factory.Services;

        services.Should().NotBeNull();
    }
}
