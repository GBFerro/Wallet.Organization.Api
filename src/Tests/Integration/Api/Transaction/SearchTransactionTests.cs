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

public sealed class SearchTransactionTests : IntegrationTestBase
{
    private const string Endpoint = "/api/transactions";

    private static readonly JsonSerializerOptions JsonOptions = BuildJsonOptions();

    public SearchTransactionTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return200_WithOnlyCallersRows_When_ListingTransactions()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var callerId = await SeedUserAsync();
        var otherId = await SeedUserAsync();
        await SeedTransactionAsync(callerId, "caller-income", TransactionEnum.Income);
        await SeedTransactionAsync(callerId, "caller-expense", TransactionEnum.Expense);
        await SeedTransactionAsync(otherId, "other-income", TransactionEnum.Income);

        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.GetAsync(Endpoint);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<SearchResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();

        var descriptions = body.Data!.Select(d => d.Description).ToList();

        descriptions.Should().Contain("caller-income");
        descriptions.Should().Contain("caller-expense");
        descriptions.Should().NotContain("other-income");
        body.Data.Should().HaveCount(2);
    }

    [SkippableFact]
    public async Task Should_Return200_FilteredByType_When_TypeQueryProvided()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var callerId = await SeedUserAsync();
        await SeedTransactionAsync(callerId, "income-row", TransactionEnum.Income);
        await SeedTransactionAsync(callerId, "expense-row", TransactionEnum.Expense);

        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.GetAsync($"{Endpoint}?type=Income");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<SearchResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();

        body.Data!.Should().HaveCount(1);
        body.Data![0].Description.Should().Be("income-row");
        body.Data![0].Type.Should().Be(TransactionEnum.Income);
    }

    [SkippableFact]
    public async Task Should_Return200_WithEmptyList_When_NoRowsExistForCaller()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var callerId = await SeedUserAsync();
        var client = CreateAuthenticatedClient(callerId);

        // Act
        var response = await client.GetAsync(Endpoint);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<SearchResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data.Should().BeEmpty();

        // The handler should attach the Transactions.Empty warning when no rows exist.
        body.Warnings.Should().NotBeNullOrEmpty();
        body.Warnings!.Select(w => w.Message)
            .Should()
            .Contain(msg =>
                msg != null && msg.Contains("Não foram encontradas transações.")
            );
    }

    [SkippableFact]
    public async Task Should_Return200_IsolatedRows_When_TwoUsersHaveSeparateTransactions()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userAId = await SeedUserAsync();
        var userBId = await SeedUserAsync();

        var a1 = await SeedTransactionAsync(userAId, "A-1", TransactionEnum.Income);
        var a2 = await SeedTransactionAsync(userAId, "A-2", TransactionEnum.Expense);
        var b1 = await SeedTransactionAsync(userBId, "B-1", TransactionEnum.Income);

        var clientA = CreateAuthenticatedClient(userAId);

        // Act
        var responseA = await clientA.GetAsync(Endpoint);

        // Assert
        responseA.StatusCode.Should().Be(HttpStatusCode.OK);
        var bodyA = await responseA.Content.ReadFromJsonAsync<SearchResultEnvelope>(
            JsonOptions
        );
        bodyA.Should().NotBeNull();
        bodyA!.Data.Should().NotBeNull();

        var descriptionsA = bodyA.Data!.Select(d => d.Description).ToList();
        descriptionsA.Should().Contain(new[] { "A-1", "A-2" });
        descriptionsA.Should().NotContain("B-1");
        bodyA.Data!.Select(d => d.Id).Should().BeEquivalentTo(new[] { a1, a2 });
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
        var response = await client.GetAsync(Endpoint);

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
        TransactionEnum type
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
                    Frequency = RecurrenceEnum.OneTime,
                    Method = PaymentMethodEnum.Pix,
                    BankInfo = new Bank
                    {
                        Name = "Seed Bank",
                        Card = CardEnum.Physical,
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

    private sealed class SearchResultEnvelope
    {
        public List<TransactionItem>? Data { get; set; }
        public List<WarningEnvelope>? Warnings { get; set; }
    }

    private sealed class TransactionItem
    {
        public Guid Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public TransactionEnum Type { get; set; }
        public DateOnly Date { get; set; }
    }

    private sealed class WarningEnvelope
    {
        public string? Code { get; set; }
        public string? Message { get; set; }
    }
}
