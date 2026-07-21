using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class CreateTransactionTests : IntegrationTestBase
{
    private const string Endpoint = "/api/transactions";

    private static readonly JsonSerializerOptions JsonOptions = BuildJsonOptions();

    public CreateTransactionTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return201_AndPersistRow_When_DescriptionIsValid()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var client = CreateAuthenticatedClient(userId);
        var description = $"create-ok-{Guid.NewGuid():N}";
        var command = BuildCommand(
            description,
            amount: 100m,
            type: TransactionType.Expense
        );

        // Act
        var response = await client.PostAsync(Endpoint, JsonBody(command));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = assertCtx
            .Transactions.IgnoreQueryFilters()
            .Include(t => t.Payment)
            .SingleOrDefault(t => t.Description == description);

        saved.Should().NotBeNull();
        saved!.UserId.Should().Be(userId);
        saved.Payment.Should().NotBeNull();
        saved.Payment!.Amount.Should().Be(100m);
    }

    [SkippableFact]
    public async Task Should_Return400_When_DescriptionExceeds250Characters()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var client = CreateAuthenticatedClient(userId);
        var command = BuildCommand(
            new string('x', 251),
            amount: 50m,
            type: TransactionType.Expense
        );

        // Act
        var response = await client.PostAsync(Endpoint, JsonBody(command));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx.Transactions.IgnoreQueryFilters().Count().Should().Be(0);
    }

    [SkippableFact]
    public async Task Should_Return400_When_DescriptionIsMissing()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var client = CreateAuthenticatedClient(userId);
        var command = BuildCommand(
            string.Empty,
            amount: 50m,
            type: TransactionType.Expense
        );

        // Act
        var response = await client.PostAsync(Endpoint, JsonBody(command));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx.Transactions.IgnoreQueryFilters().Count().Should().Be(0);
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
        var command = BuildCommand(
            $"anon-{Guid.NewGuid():N}",
            amount: 10m,
            type: TransactionType.Expense
        );

        // Act
        var response = await client.PostAsync(Endpoint, JsonBody(command));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx.Transactions.IgnoreQueryFilters().Count().Should().Be(0);
    }

    private async Task<Guid> SeedUserAsync()
    {
        using var seedScope = NewScope();
        var ctx = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = seedScope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var user = await TestDataSeeder.SeedUserAsync(ctx, hasher);
        return user.Id;
    }

    private static CreateTransactionCommand BuildCommand(
        string description,
        decimal amount,
        TransactionType type
    ) =>
        new()
        {
            Type = type,
            Description = description,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Payment = new CreateTransactionCommand.PaymentCommand
            {
                Amount = amount,
                Currency = "BRL",
                Frequency = RecurrenceType.OneTime,
                Method = PaymentMethodType.Pix,
                BankInfo = new CreateTransactionCommand.BankCommand
                {
                    Name = "Test Bank",
                    Card = CardType.Physical,
                },
            },
        };

    private static JsonSerializerOptions BuildJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
        };
        return options;
    }

    private static StringContent JsonBody<T>(T payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }
}
