using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Auth;

public sealed class SignInTests : IntegrationTestBase
{
    private const string SignInEndpoint = "/api/auth/sign-in";

    public SignInTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return200_WithTokens_When_CredentialsAreValid()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var email = $"signin-ok-{Guid.NewGuid():N}@test.local";
        var password = "Test@1234";

        using var seedScope = NewScope();
        var seedCtx = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = seedScope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        await TestDataSeeder.SeedUserAsync(
            seedCtx,
            hasher,
            email: email,
            password: password
        );

        var client = CreateClient();
        var command = new SignInCommand { Email = email, Password = password };

        // Act
        var response = await client.PostAsJsonAsync(SignInEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<SignInResultEnvelope>();
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.AccessToken.Should().NotBeNullOrEmpty();
        body.Data.RefreshToken.Should().NotBeNullOrEmpty();

        var handler = new JwtSecurityTokenHandler();
        var accessJwt = handler.ReadJwtToken(body.Data.AccessToken);
        var refreshJwt = handler.ReadJwtToken(body.Data.RefreshToken);

        accessJwt.Should().NotBeNull();
        refreshJwt.Should().NotBeNull();
        accessJwt
            .Claims.Should()
            .Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == email);
    }

    [SkippableFact]
    public async Task Should_Return400_When_EmailIsNotRegistered()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var client = CreateClient();
        var command = new SignInCommand
        {
            Email = $"ghost-{Guid.NewGuid():N}@test.local",
            Password = "Whatever@1234",
        };

        // Act
        var response = await client.PostAsJsonAsync(SignInEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var payload = await response.Content.ReadFromJsonAsync<ResultEnvelope>();
        payload.Should().NotBeNull();
        payload!.Errors.Should().NotBeNullOrEmpty();
        payload.Errors![0].Code.Should().Be((int)HttpStatusCode.BadRequest);
    }

    [SkippableFact]
    public async Task Should_Return400_When_PasswordIsWrong()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var email = $"signin-bad-{Guid.NewGuid():N}@test.local";

        using var seedScope = NewScope();
        var seedCtx = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = seedScope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        await TestDataSeeder.SeedUserAsync(
            seedCtx,
            hasher,
            email: email,
            password: "Correct@1234"
        );

        var client = CreateClient();
        var command = new SignInCommand { Email = email, Password = "Wrong@5678" };

        // Act
        var response = await client.PostAsJsonAsync(SignInEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var payload = await response.Content.ReadFromJsonAsync<ResultEnvelope>();
        payload.Should().NotBeNull();
        payload!.Errors.Should().NotBeNullOrEmpty();
        payload.Errors![0].Code.Should().Be((int)HttpStatusCode.BadRequest);
    }

    private sealed class SignInResultEnvelope
    {
        public SignInResponse? Data { get; set; }
        public List<ErrorEnvelope>? Errors { get; set; }
    }

    private sealed class ResultEnvelope
    {
        public List<ErrorEnvelope>? Errors { get; set; }
    }

    private sealed class ErrorEnvelope
    {
        public int Code { get; set; }
        public string? Message { get; set; }
    }
}
