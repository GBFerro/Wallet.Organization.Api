using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class SearchTransactionByIdTests : IntegrationTestBase
{
    private const string EndpointBase = "/api/transactions";

    private static readonly JsonSerializerOptions JsonOptions = BuildJsonOptions();

    public SearchTransactionByIdTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return200_WithMatchingBody_When_IdBelongsToCaller()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var transactionId = await SeedTransactionAsync(
            userId,
            description: "Lookup row",
            type: TransactionType.Income,
            amount: 333m
        );

        var client = CreateAuthenticatedClient(userId);

        // Act
        var response = await client.GetAsync($"{EndpointBase}/{transactionId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<SearchByIdResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();

        body.Data!.Id.Should().Be(transactionId);
        body.Data.Description.Should().Be("Lookup row");
        body.Data.Type.Should().Be(TransactionType.Income);
    }

    [SkippableFact]
    public async Task Should_Return404_WithTransactionNotFoundCode_When_IdIsUnknown()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var client = CreateAuthenticatedClient(userId);
        var unknownId = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"{EndpointBase}/{unknownId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var body = await response.Content.ReadFromJsonAsync<SearchByIdResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Errors.Should().NotBeNullOrEmpty();

        body.Errors![0].Message.Should().Contain("não existe");
    }

    [SkippableFact]
    public async Task Should_Return404_When_RowBelongsToOtherTenant()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var callerId = await SeedUserAsync();
        var otherId = await SeedUserAsync();
        var transactionId = await SeedTransactionAsync(
            otherId,
            "Foreign row",
            type: TransactionType.Expense
        );

        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.GetAsync($"{EndpointBase}/{transactionId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var body = await response.Content.ReadFromJsonAsync<SearchByIdResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Errors.Should().NotBeNullOrEmpty();

        body.Errors![0].Message.Should().Contain("não existe");
    }

    [SkippableFact]
    public async Task Should_Return401_When_CallerIsAnonymous()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var transactionId = await SeedTransactionAsync(
            userId,
            "Protected row",
            type: TransactionType.Expense
        );

        var client = CreateClient();

        // Act
        var response = await client.GetAsync($"{EndpointBase}/{transactionId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<Guid> SeedUserAsync()
    {
        using var seedScope = NewScope();
        var ctx = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = seedScope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var user = await TestDataSeeder.SeedUserAsync(ctx, hasher);
        return user.Id;
    }

    private async Task<Guid> SeedTransactionAsync(
        Guid userId,
        string description,
        TransactionType type,
        decimal amount = 100m
    )
    {
        using var seedScope = NewScope();
        var ctx = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var transaction = await TestDataSeeder.SeedTransactionAsync(
            ctx,
            userId,
            configure: t =>
            {
                t.Description = description;
                t.Type = type;
                t.Date = DateOnly.FromDateTime(DateTime.UtcNow);
                t.Payment = new Payment
                {
                    Amount = amount,
                    Currency = "BRL",
                    Frequency = RecurrenceType.OneTime,
                    Method = PaymentMethodType.Pix,
                    BankInfo = new Bank
                    {
                        Name = "Seed Bank",
                        Card = CardType.Physical,
                    },
                };
            }
        );
        return transaction.Id;
    }

    private static JsonSerializerOptions BuildJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
        };
        return options;
    }

    private sealed class SearchByIdResultEnvelope
    {
        public TransactionItem? Data { get; set; }
        public List<ApiError>? Errors { get; set; }
    }

    private sealed class TransactionItem
    {
        public Guid Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public TransactionType Type { get; set; }
        public DateOnly Date { get; set; }
    }

    private sealed class ApiError
    {
        public int Code { get; set; }
        public string? Message { get; set; }
    }
}
