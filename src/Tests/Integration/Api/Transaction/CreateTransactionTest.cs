using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Tests.Common;
using TransactionEntity = Wallet.Organization.Infrastructure.Data.Entities.Transaction;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class CreateTransactionTest(WalletApiFactory factory)
    : IClassFixture<WalletApiFactory>,
        IAsyncLifetime
{
    private const string Route = "api/transactions";
    private const string SignUpRoute = "api/auth/sign-up";
    private const string SignInRoute = "api/auth/sign-in";
    private const string StrongPassword = "Sup3r-S3cretPwd";

    private static readonly DateOnly TransactionDate = new(2026, 3, 4);

    private readonly WalletApiFactory _factory = factory;
    private readonly HttpClient _client = factory.CreateClient();

    private Guid _userId;

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync();
        _userId = await AuthenticateAsync();
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<Guid> AuthenticateAsync()
    {
        using var signUp = await _client.PostAsJsonAsync(
            SignUpRoute,
            new
            {
                email = "ada@wallet.dev",
                username = "ada",
                password = StrongPassword,
            },
            TestContext.Current.CancellationToken
        );
        signUp.StatusCode.ShouldBe(HttpStatusCode.Created);

        var userId = (await ReadBodyAsync(signUp))
            .GetProperty("data")
            .GetProperty("id")
            .GetGuid();

        using var signIn = await _client.PostAsJsonAsync(
            SignInRoute,
            new { email = "ada@wallet.dev", password = StrongPassword },
            TestContext.Current.CancellationToken
        );
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        var accessToken = (await ReadBodyAsync(signIn))
            .GetProperty("data")
            .GetProperty("accessToken")
            .GetString();

        accessToken.ShouldNotBeNullOrWhiteSpace();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            accessToken
        );

        return userId;
    }

    private static object Payload(
        string description = "aluguel",
        TransactionType type = TransactionType.Expense,
        decimal amount = 149.90m,
        string currency = "BRL",
        RecurrenceType frequency = RecurrenceType.Monthly,
        int? installment = 3,
        PaymentMethodType method = PaymentMethodType.CreditCard,
        bool withBankInfo = true
    ) =>
        new
        {
            type = type.ToString(),
            description,
            date = TransactionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            payment = new
            {
                amount,
                currency,
                frequency = frequency.ToString(),
                installment,
                method = method.ToString(),
                bankInfo = withBankInfo
                    ? new { name = "Nubank", card = nameof(CardType.Virtual) }
                    : null,
            },
        };

    private Task<HttpResponseMessage> PostAsync(object payload) =>
        _client.PostAsJsonAsync(Route, payload, TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadBodyAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken
        );

        return JsonDocument.Parse(json).RootElement.Clone();
    }

    // The tenant filter keys off IUserContext, which is empty outside a request, so
    // reading seeded rows back here has to opt out of it explicitly.
    private Task<List<TransactionEntity>> StoredTransactionsAcrossTenantsAsync() =>
        _factory.QueryAsync(db =>
            db.Transactions.IgnoreQueryFilters()
                .Include(t => t.Payment)
                    .ThenInclude(p => p!.BankInfo)
                .AsNoTracking()
                .ToListAsync(TestContext.Current.CancellationToken)
        );

    private async Task<JsonElement> PostWithCultureAsync(object payload, string culture)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Route)
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Add("Accept-Language", culture);

        using var response = await _client.SendAsync(
            request,
            TestContext.Current.CancellationToken
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        return await ReadBodyAsync(response);
    }

    private static List<string?> MessagesOf(JsonElement body) =>
        [
            .. body.GetProperty("errors")
                .EnumerateArray()
                .Select(error => error.GetProperty("message").GetString()),
        ];

    [Fact]
    public async Task CreateTransaction_WhenPayloadIsValid_ShouldReturn201WithTheCreatedId()
    {
        using var response = await PostAsync(Payload());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeTrue();
        body.GetProperty("errors").GetArrayLength().ShouldBe(0);

        var data = body.GetProperty("data");
        data.GetProperty("id").GetGuid().ShouldNotBe(Guid.Empty);
        data.GetProperty("description").GetString().ShouldBe("aluguel");
        data.GetProperty("date").GetString().ShouldBe("2026-03-04");
    }

    [Fact]
    public async Task CreateTransaction_WhenPayloadIsValid_ShouldPersistItAgainstTheCaller()
    {
        using var response = await PostAsync(Payload(description: "conta de luz"));
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var stored = (
            await StoredTransactionsAcrossTenantsAsync()
        ).ShouldHaveSingleItem();
        stored.UserId.ShouldBe(_userId);
        stored.Description.ShouldBe("conta de luz");
        stored.Date.ShouldBe(TransactionDate);
        stored.Type.ShouldBe(TransactionType.Expense);
    }

    [Fact]
    public async Task CreateTransaction_ShouldPersistThePaymentAndItsBankInfo()
    {
        using var response = await PostAsync(Payload());
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var stored = (
            await StoredTransactionsAcrossTenantsAsync()
        ).ShouldHaveSingleItem();
        var payment = stored.Payment.ShouldNotBeNull();
        payment.Amount.ShouldBe(149.90m);
        payment.Currency.ShouldBe("BRL");
        payment.Frequency.ShouldBe(RecurrenceType.Monthly);
        payment.Installment.ShouldBe(3);
        payment.Method.ShouldBe(PaymentMethodType.CreditCard);

        var bank = payment.BankInfo.ShouldNotBeNull();
        bank.Name.ShouldBe("Nubank");
        bank.Card.ShouldBe(CardType.Virtual);
    }

    [Fact]
    public async Task CreateTransaction_WhenBankInfoIsAbsent_ShouldPersistThePaymentWithoutIt()
    {
        using var response = await PostAsync(Payload(withBankInfo: false));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var stored = (
            await StoredTransactionsAcrossTenantsAsync()
        ).ShouldHaveSingleItem();
        stored.Payment.ShouldNotBeNull().BankInfo.ShouldBeNull();
    }

    [Fact]
    public async Task CreateTransaction_ShouldMakeTheTransactionVisibleToTheSearchRoute()
    {
        using var created = await PostAsync(Payload(description: "mercado"));
        var id = (await ReadBodyAsync(created))
            .GetProperty("data")
            .GetProperty("id")
            .GetGuid();

        using var found = await _client.GetAsync(
            $"{Route}/{id}",
            TestContext.Current.CancellationToken
        );

        found.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadBodyAsync(found))
            .GetProperty("data")
            .GetProperty("description")
            .GetString()
            .ShouldBe("mercado");
    }

    [Fact]
    public async Task CreateTransaction_WhenAnonymous_ShouldReturn401AndPersistNothing()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.PostAsJsonAsync(
            Route,
            Payload(),
            TestContext.Current.CancellationToken
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await StoredTransactionsAcrossTenantsAsync()).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateTransaction_WhenDescriptionIsBlank_ShouldReturn400AsValidation(
        string description
    )
    {
        using var response = await PostAsync(Payload(description: description));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeFalse();
        body.GetProperty("errors")[0]
            .GetProperty("code")
            .GetString()
            .ShouldBe(ErrorCatalog.TransactionDescriptionRequired);
    }

    [Theory]
    [InlineData("pt-br", "A descrição é obrigatória.")]
    [InlineData("en-us", "Description is required.")]
    public async Task CreateTransaction_WhenDescriptionIsBlank_ShouldTranslateTheFieldMessage(
        string culture,
        string expectedMessage
    )
    {
        var body = await PostWithCultureAsync(Payload(description: ""), culture);

        MessagesOf(body).ShouldContain(expectedMessage);
    }

    [Theory]
    [InlineData("pt-br", "O valor deve ser maior que zero.")]
    [InlineData("en-us", "Amount must be greater than zero.")]
    public async Task CreateTransaction_WhenAmountIsNotPositive_ShouldTranslateTheFieldMessage(
        string culture,
        string expectedMessage
    )
    {
        var body = await PostWithCultureAsync(Payload(amount: 0m), culture);

        MessagesOf(body).ShouldContain(expectedMessage);
    }

    [Theory]
    [InlineData("pt-br", "A moeda deve ser um código ISO de 3 letras.")]
    [InlineData("en-us", "Currency must be a 3-letter ISO code.")]
    public async Task CreateTransaction_WhenCurrencyIsNotThreeLetters_ShouldTranslateTheFieldMessage(
        string culture,
        string expectedMessage
    )
    {
        var body = await PostWithCultureAsync(Payload(currency: "BR"), culture);

        MessagesOf(body).ShouldContain(expectedMessage);
    }

    [Theory]
    [InlineData("pt-br", "O parcelamento só é permitido em recorrência mensal.")]
    [InlineData("en-us", "Instalments are only allowed with a monthly recurrence.")]
    public async Task CreateTransaction_WhenInstallmentIsSetOnNonMonthlyFrequency_ShouldTranslateTheFieldMessage(
        string culture,
        string expectedMessage
    )
    {
        var body = await PostWithCultureAsync(
            Payload(frequency: RecurrenceType.OneTime, installment: 6),
            culture
        );

        MessagesOf(body).ShouldContain(expectedMessage);
    }

    [Fact]
    public async Task CreateTransaction_WhenValidationFails_ShouldPersistNothing()
    {
        using var response = await PostAsync(Payload(amount: -1m));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await StoredTransactionsAcrossTenantsAsync()).ShouldBeEmpty();
    }
}
