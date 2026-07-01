using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Command.v1.RefreshToken;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Auth;

public sealed class RefreshTokenTests : IntegrationTestBase
{
    private const string SignInEndpoint = "/api/auth/sign-in";
    private const string RefreshTokenEndpoint = "/api/auth/refresh-token";

    public RefreshTokenTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return200_WithNewTokens_When_RefreshTokenIsValid()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var email = $"refresh-ok-{Guid.NewGuid():N}@test.local";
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
        var signInResponse = await client.PostAsJsonAsync(
            SignInEndpoint,
            new SignInCommand { Email = email, Password = password }
        );
        signInResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var signInBody =
            await signInResponse.Content.ReadFromJsonAsync<SignInResultEnvelope>();
        signInBody.Should().NotBeNull();
        signInBody!.Data.Should().NotBeNull();
        signInBody.Data!.RefreshToken.Should().NotBeNullOrEmpty();

        var refreshCommand = new RefreshTokenCommand
        {
            RefreshToken = signInBody.Data.RefreshToken!,
        };

        // Act
        var response = await client.PostAsJsonAsync(
            RefreshTokenEndpoint,
            refreshCommand
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body =
            await response.Content.ReadFromJsonAsync<RefreshTokenResultEnvelope>();
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.AccessToken.Should().NotBeNullOrEmpty();
        body.Data.RefreshToken.Should().NotBeNullOrEmpty();

        var handler = new JwtSecurityTokenHandler();
        var newAccess = handler.ReadJwtToken(body.Data.AccessToken);
        var newRefresh = handler.ReadJwtToken(body.Data.RefreshToken);

        newAccess.Should().NotBeNull();
        newRefresh.Should().NotBeNull();
        newAccess
            .Claims.Should()
            .Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == email);

        var originalSession = handler
            .ReadJwtToken(signInBody.Data.RefreshToken!)
            .Claims.FirstOrDefault(c => c.Type == "sessionId")
            ?.Value;
        var newSession = newRefresh
            .Claims.FirstOrDefault(c => c.Type == "sessionId")
            ?.Value;

        newSession.Should().NotBeNullOrEmpty();
        // Production handler reuses the session id from the original refresh token.
        newSession.Should().Be(originalSession);
    }

    [SkippableFact]
    public async Task Should_Return401_When_RefreshTokenIsMalformed()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var client = CreateClient();
        var command = new RefreshTokenCommand
        {
            RefreshToken = "this.is.not.a.valid.jwt",
        };

        // Act
        var response = await client.PostAsJsonAsync(RefreshTokenEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var payload = await response.Content.ReadFromJsonAsync<ResultEnvelope>();
        payload.Should().NotBeNull();
        payload!.Errors.Should().NotBeNullOrEmpty();
        payload.Errors![0].Code.Should().Be((int)HttpStatusCode.Unauthorized);
    }

    [SkippableFact]
    public async Task Should_Return401_When_RefreshTokenIsEmpty()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var client = CreateClient();
        var command = new RefreshTokenCommand { RefreshToken = string.Empty };

        // Act
        var response = await client.PostAsJsonAsync(RefreshTokenEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var payload = await response.Content.ReadFromJsonAsync<ResultEnvelope>();
        payload.Should().NotBeNull();
        payload!.Errors.Should().NotBeNullOrEmpty();
        payload.Errors![0].Code.Should().Be((int)HttpStatusCode.Unauthorized);
    }

    private sealed class SignInResultEnvelope
    {
        public SignInResponse? Data { get; set; }
    }

    private sealed class RefreshTokenResultEnvelope
    {
        public RefreshTokenResponse? Data { get; set; }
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
