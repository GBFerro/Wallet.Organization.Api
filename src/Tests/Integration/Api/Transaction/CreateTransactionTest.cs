using System.Net;
using System.Net.Http.Json;
using Bogus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.IntegrationTests.Fixtures;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public class CreateTransactionTest(WalletApiFactory factory)
    : IClassFixture<WalletApiFactory>
{
    private const string Route = "/api/v1/transaction";
    private readonly HttpClient _client = factory.CreateClient();
    private readonly Faker _faker = new("pt_BR");

    private object ValidRequestBody(bool withBankInfo = true) =>
        new
        {
            type = "Expense",
            description = _faker.Commerce.ProductDescription(),
            date = DateTime.UtcNow,
            payment = new
            {
                amount = _faker.Finance.Amount(1, 5_000),
                frequency = "Once",
                installment = 1,
                currency = "BRL",
                method = "CreditCard",
                bankInfo = withBankInfo
                    ? new
                    {
                        name = _faker.Company.CompanyName(),
                        card = _faker.Finance.CreditCardNumber(),
                    }
                    : null,
            },
        };

    [Fact]
    public async Task Post_WithAuthenticatedUserAndValidPayload_ShouldReturn201()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _factory.UserContext.AuthenticateAs(userId);
        var body = ValidRequestBody();

        // Act
        var response = await _client.PostAsJsonAsync(
            Route,
            body,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<
            ApiResponseDto<CreateTransactionResponseDto>
        >(TestContext.Current.CancellationToken);

        payload.ShouldNotBeNull();
        payload.Errors.ShouldBeEmpty();
        payload.Data.ShouldNotBeNull();
        payload.Data.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task Post_ShouldPersistTransactionInDatabase()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _factory.UserContext.AuthenticateAs(userId);
        var description = $"integration-{Guid.NewGuid():N}";

        var request = new
        {
            type = "Expense",
            description,
            date = DateTime.UtcNow,
            payment = new
            {
                amount = 123.45m,
                frequency = "Once",
                installment = 1,
                currency = "BRL",
                method = "Pix",
                bankInfo = (object?)null,
            },
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            Route,
            request,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var saved = await db
            .Transactions.AsNoTracking()
            .SingleOrDefaultAsync(
                t => t.Description == description,
                TestContext.Current.CancellationToken
            );

        saved.ShouldNotBeNull();
        saved.UserId.ShouldBe(userId);
    }

    [Fact]
    public async Task Post_WithAnonymousUser_ShouldReturnErrorEnvelope()
    {
        // Arrange
        _factory.UserContext.SignOut();
        var body = ValidRequestBody();

        // Act
        var response = await _client.PostAsJsonAsync(
            Route,
            body,
            TestContext.Current.CancellationToken
        );

        // Assert
        // ATENÇÃO: hoje o ErrorCatalog.Unauthorized não tem case no switch
        // ToStatusCode do BaseController, então cai no default (500).
        // Provavelmente o desejado é 401/403 — este teste documenta o
        // comportamento atual; ajuste quando adicionar o case no switch.
        response.IsSuccessStatusCode.ShouldBeFalse();

        var payload = await response.Content.ReadFromJsonAsync<
            ApiResponseDto<CreateTransactionResponseDto>
        >(TestContext.Current.CancellationToken);

        payload.ShouldNotBeNull();
        payload.Data.ShouldBeNull();
        payload.Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Post_WithInvalidPayload_ShouldReturn400FromModelValidation()
    {
        // Arrange
        _factory.UserContext.AuthenticateAs(Guid.NewGuid());
        var invalidBody = new { }; // corpo vazio

        // Act
        var response = await _client.PostAsJsonAsync(
            Route,
            invalidBody,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}

// -------------------------------------------------------------------
// DTOs de leitura usados só nos testes (espelham o envelope da API).
// Mantê-los separados evita acoplar os testes aos tipos internos.
// -------------------------------------------------------------------

public sealed record ApiResponseDto<T>(
    T? Data,
    List<ErrorDto> Errors,
    List<WarningDto> Warnings
);

public sealed record ErrorDto(string Code, string Message);

public sealed record WarningDto(string Code, string Message);

public sealed record CreateTransactionResponseDto(Guid Id);
