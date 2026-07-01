using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Command.v1.UpdateTransaction;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class UpdateTransactionTests : IntegrationTestBase
{
    private const string EndpointBase = "/api/transactions";

    private static readonly JsonSerializerOptions JsonOptions = BuildJsonOptions();

    public UpdateTransactionTests(PostgresFixture postgres)
        : base(postgres) { }

    [SkippableFact]
    public async Task Should_Return202_WithUpdatedTrue_When_RowBelongsToCaller()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var transactionId = await SeedTransactionAsync(userId, "Before update");

        var client = CreateAuthenticatedClient(userId);
        var command = BuildCommand(
            description: "After update",
            type: TransactionEnum.Income,
            amount: 250m
        );

        // Act
        var response = await client.PutAsync(
            $"{EndpointBase}/{transactionId}",
            JsonBody(command)
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<UpdateResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.Updated.Should().BeTrue();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = assertCtx
            .Transactions.IgnoreQueryFilters()
            .Include(t => t.Payment)
            .Single(t => t.Id == transactionId);

        saved.Description.Should().Be("After update");
        saved.Type.Should().Be(TransactionEnum.Income);
        saved.Payment.Should().NotBeNull();
        saved.Payment!.Amount.Should().Be(250m);
    }

    [SkippableFact]
    public async Task Should_Return202_WithUpdatedFalse_When_IdIsUnknown()
    {
        Skip.IfNot(
            Postgres.IsAvailable,
            "Docker / Testcontainers unavailable — integration test skipped."
        );

        // Arrange
        var userId = await SeedUserAsync();
        var client = CreateAuthenticatedClient(userId);
        var unknownId = Guid.NewGuid();
        var command = BuildCommand("ghost", TransactionEnum.Expense, 99m);

        // Act
        var response = await client.PutAsync(
            $"{EndpointBase}/{unknownId}",
            JsonBody(command)
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<UpdateResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.Updated.Should().BeFalse();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        assertCtx.Transactions.IgnoreQueryFilters().Count().Should().Be(0);
    }

    [SkippableFact]
    public async Task Should_Return202_WithUpdatedFalse_When_RowBelongsToOtherTenant()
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
            "Owned by other tenant",
            type: TransactionEnum.Income,
            amount: 500m
        );

        var client = CreateAuthenticatedClient(callerId);
        var command = BuildCommand("Attempted takeover", TransactionEnum.Expense, 1m);

        // Act
        var response = await client.PutAsync(
            $"{EndpointBase}/{transactionId}",
            JsonBody(command)
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<UpdateResultEnvelope>(
            JsonOptions
        );
        body.Should().NotBeNull();
        body!.Data.Should().NotBeNull();
        body.Data!.Updated.Should().BeFalse();

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var untouched = assertCtx
            .Transactions.IgnoreQueryFilters()
            .Include(t => t.Payment)
            .Single(t => t.Id == transactionId);

        untouched.Description.Should().Be("Owned by other tenant");
        untouched.Type.Should().Be(TransactionEnum.Income);
        untouched.UserId.Should().Be(otherId);
        untouched.Payment!.Amount.Should().Be(500m);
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
        var command = BuildCommand("Should not apply", TransactionEnum.Expense, 1m);

        // Act
        var response = await client.PutAsync(
            $"{EndpointBase}/{transactionId}",
            JsonBody(command)
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var assertScope = NewScope();
        var assertCtx = assertScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = assertCtx
            .Transactions.IgnoreQueryFilters()
            .Single(t => t.Id == transactionId);

        saved.Description.Should().Be("Protected row");
        saved.UserId.Should().Be(userId);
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
        TransactionEnum type = TransactionEnum.Expense,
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

    private static UpdateTransactionCommand BuildCommand(
        string description,
        TransactionEnum type,
        decimal amount
    ) =>
        new()
        {
            Type = type,
            Description = description,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Payment = new UpdateTransactionCommand.PaymentCommand
            {
                Amount = amount,
                Currency = "BRL",
                Method = PaymentMethodEnum.CreditCard,
                BankInfo = new CreateTransactionCommand.BankCommand
                {
                    Name = "Updated Bank",
                    Card = CardEnum.Virtual,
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

    private sealed class UpdateResultEnvelope
    {
        public UpdateData? Data { get; set; }
    }

    private sealed class UpdateData
    {
        public bool Updated { get; set; }
    }
}
