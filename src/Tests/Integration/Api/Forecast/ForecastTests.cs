using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Forecast;

public sealed class ForecastTests : IntegrationTestBase
{
    private const string Endpoint = "/api/forecast";

    public ForecastTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return200_WithStartDateAndProjections_When_PeriodIsYear()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var callerId = Guid.NewGuid();
        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.GetAsync($"{Endpoint}?period=Year");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<ForecastEnvelope>();

        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.StartDate.Should().NotBe(default);
        body.Data.Projections.Should().NotBeNull();
    }

    [SkippableFact]
    public async Task Should_Return200_WithStartDateAndProjections_When_PeriodIsQuarter()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var callerId = Guid.NewGuid();
        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.GetAsync($"{Endpoint}?period=Quarter");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<ForecastEnvelope>();

        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.StartDate.Should().NotBe(default);
        body.Data.Projections.Should().NotBeNull();
    }

    [SkippableFact]
    public async Task Should_Return401_When_CallerIsAnonymous()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var client = CreateClient();

        // Act
        var response = await client.GetAsync($"{Endpoint}?period=Year");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed class ForecastEnvelope
    {
        public ForecastData? Data { get; set; }
    }

    private sealed class ForecastData
    {
        public DateOnly StartDate { get; set; }

        public List<ProjectionItem>? Projections { get; set; }
    }

    private sealed class ProjectionItem
    {
        public DateOnly Date { get; set; }
        public decimal Net { get; set; }
    }
}
