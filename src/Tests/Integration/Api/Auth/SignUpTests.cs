using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Command.v1.SignUp;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Auth;

public sealed class SignUpTests : IntegrationTestBase
{
    private const string SignUpEndpoint = "/api/auth/sign-up";

    public SignUpTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return201_AndPersistUser_When_EmailIsNew()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var client = CreateClient();
        var email = $"signup-ok-{Guid.NewGuid():N}@test.local";
        var username = $"signup-ok-{Guid.NewGuid():N}";
        var password = "Test@1234";
        var command = new SignUpCommand
        {
            Email = email,
            Username = username,
            Password = password,
        };

        // Act
        var response = await client.PostAsJsonAsync(SignUpEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var scope = NewScope();
        var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = ctx.Users.SingleOrDefault(u => u.Email == email);

        saved.Should().NotBeNull();
        saved!.PasswordHash.Should().NotBeNullOrEmpty();
        saved.PasswordHash.Should().NotBe(password);
        saved.Salt.Should().NotBeNullOrEmpty();
        Convert.FromHexString(saved.Salt).Length.Should().BeGreaterThan(0);
        saved.Username.Should().Be(username);
    }

    [SkippableFact]
    public async Task Should_Return409_When_EmailAlreadyExists()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        using var seedScope = NewScope();
        var seedCtx = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = seedScope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var email = $"signup-dup-{Guid.NewGuid():N}@test.local";
        await TestDataSeeder.SeedUserAsync(
            seedCtx,
            hasher,
            email: email,
            password: "Test@1234"
        );

        var countBefore = seedCtx.Users.Count(u => u.Email == email);

        var client = CreateClient();
        var command = new SignUpCommand
        {
            Email = email,
            Username = "second-attempt",
            Password = "Other@5678",
        };

        // Act
        var response = await client.PostAsJsonAsync(SignUpEndpoint, command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var payload = await response.Content.ReadFromJsonAsync<ResultEnvelope>();
        payload.Should().NotBeNull();
        payload!.Errors.Should().NotBeNullOrEmpty();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var countAfter = assertCtx.Users.Count(u => u.Email == email);

        countAfter.Should().Be(countBefore);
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
