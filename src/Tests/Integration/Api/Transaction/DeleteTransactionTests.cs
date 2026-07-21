using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Command.v1.DeleteTransaction;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class DeleteTransactionTests : IntegrationTestBase
{
    private const string EndpointBase = "/api/transactions";

    private static readonly JsonSerializerOptions JsonOptions = BuildJsonOptions();

    public DeleteTransactionTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return202_WithDeletedTrue_When_RowBelongsToCaller()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var transactionId = await SeedTransactionAsync(userId, "To delete");

        var client = CreateAuthenticatedClient(userId);
        var command = new DeleteTransactionCommand { Id = transactionId };

        // Act
        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, $"{EndpointBase}/{transactionId}")
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<DeleteResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.Deleted.Should().BeTrue();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx
            .Transactions.IgnoreQueryFilters()
            .Any(t => t.Id == transactionId)
            .Should()
            .BeFalse();
    }

    [SkippableFact]
    public async Task Should_Return202_WithDeletedFalse_When_IdIsUnknown()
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
        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, $"{EndpointBase}/{unknownId}")
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<DeleteResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.Deleted.Should().BeFalse();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx.Transactions.IgnoreQueryFilters().Count().Should().Be(0);
    }

    [SkippableFact]
    public async Task Should_Return202_WithDeletedFalse_When_RowBelongsToOtherTenant()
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
            type: TransactionType.Income
        );

        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, $"{EndpointBase}/{transactionId}")
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<DeleteResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.Deleted.Should().BeFalse();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx
            .Transactions.IgnoreQueryFilters()
            .Any(t => t.Id == transactionId && t.UserId == otherId)
            .Should()
            .BeTrue();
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
        var transactionId = await SeedTransactionAsync(userId, "Protected row");

        var client = CreateClient();

        // Act
        var response = await client.SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, $"{EndpointBase}/{transactionId}")
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx
            .Transactions.IgnoreQueryFilters()
            .Any(t => t.Id == transactionId)
            .Should()
            .BeTrue();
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
        TransactionType type = TransactionType.Expense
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
                    Amount = 100m,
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
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return options;
    }

    private sealed class DeleteResultEnvelope
    {
        public DeleteData? Data { get; set; }
    }

    private sealed class DeleteData
    {
        public bool Deleted { get; set; }
    }
}
