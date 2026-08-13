using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Tests.Common;
using TransactionEntity = Wallet.Organization.Infrastructure.Data.Entities.Transaction;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class UpdateTransactionTest(WalletApiFactory factory)
    : IClassFixture<WalletApiFactory>,
        IAsyncLifetime
{
    private const string Route = "api/transactions";
    private const string SignUpRoute = "api/auth/sign-up";
    private const string SignInRoute = "api/auth/sign-in";
    private const string StrongPassword = "Sup3r-S3cretPwd";

    private static readonly DateOnly OriginalDate = new(2026, 3, 4);
    private static readonly DateOnly EditedDate = new(2026, 9, 21);

    private readonly WalletApiFactory _factory = factory;
    private readonly HttpClient _client = factory.CreateClient();

    public async ValueTask InitializeAsync()
    {
        await _factory.ResetAsync();
        await AuthenticateAsync();
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task AuthenticateAsync()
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

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            accessToken
        );
    }

    private static object Payload(
        string description = "aluguel",
        decimal amount = 149.90m,
        DateOnly? date = null,
        TransactionType type = TransactionType.Expense,
        PaymentMethodType method = PaymentMethodType.CreditCard,
        string bankName = "Nubank",
        bool withBankInfo = true
    ) =>
        new
        {
            type = type.ToString(),
            description,
            date = (date ?? OriginalDate).ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            ),
            payment = new
            {
                amount,
                currency = "BRL",
                frequency = nameof(RecurrenceType.OneTime),
                installment = (int?)null,
                method = method.ToString(),
                bankInfo = withBankInfo
                    ? new { name = bankName, card = nameof(CardType.Virtual) }
                    : null,
            },
        };

    private static async Task<JsonElement> ReadBodyAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken
        );

        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private async Task<JsonElement> CreateAsync()
    {
        using var response = await _client.PostAsJsonAsync(
            Route,
            Payload(),
            TestContext.Current.CancellationToken
        );
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await ReadBodyAsync(response)).GetProperty("data");
    }

    private Task<HttpResponseMessage> PutAsync(Guid id, object payload) =>
        _client.PutAsJsonAsync(
            $"{Route}/{id}",
            payload,
            TestContext.Current.CancellationToken
        );

    private Task<TransactionEntity> StoredAsync(Guid id) =>
        _factory.QueryAsync(db =>
            db.Transactions.IgnoreQueryFilters()
                .Include(t => t.Payment)
                    .ThenInclude(p => p!.BankInfo)
                .AsNoTracking()
                .SingleAsync(t => t.Id == id, TestContext.Current.CancellationToken)
        );

    [Fact]
    public async Task Update_ShouldReturnTheUpdatedTransaction()
    {
        var id = (await CreateAsync()).GetProperty("id").GetGuid();

        using var response = await PutAsync(
            id,
            Payload(
                description: "aluguel reajustado",
                amount: 320.50m,
                date: EditedDate
            )
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var data = (await ReadBodyAsync(response)).GetProperty("data");

        data.GetProperty("id").GetGuid().ShouldBe(id);
        data.GetProperty("description").GetString().ShouldBe("aluguel reajustado");
        data.GetProperty("payment")
            .GetProperty("amount")
            .GetDecimal()
            .ShouldBe(320.50m);
    }

    [Fact]
    public async Task Update_ShouldPersistTheEditedValues()
    {
        var id = (await CreateAsync()).GetProperty("id").GetGuid();

        using var response = await PutAsync(
            id,
            Payload(
                description: "aluguel reajustado",
                amount: 320.50m,
                date: EditedDate,
                method: PaymentMethodType.Pix,
                bankName: "Itau"
            )
        );
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var stored = await StoredAsync(id);

        stored.Description.ShouldBe("aluguel reajustado");
        stored.Date.ShouldBe(EditedDate);
        stored.Payment!.Amount.ShouldBe(320.50m);
        stored.Payment.Method.ShouldBe(PaymentMethodType.Pix);
        stored.Payment.BankInfo!.Name.ShouldBe("Itau");
    }

    [Fact]
    public async Task Update_ShouldKeepThePaymentAndBankRowsInsteadOfReplacingThem()
    {
        var created = await CreateAsync();
        var id = created.GetProperty("id").GetGuid();
        var paymentId = created.GetProperty("payment").GetProperty("id").GetGuid();

        using var response = await PutAsync(id, Payload(description: "reajustado"));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var stored = await StoredAsync(id);

        stored.Payment!.Id.ShouldBe(paymentId);

        var paymentRows = await _factory.QueryAsync(db =>
            db.Set<Wallet.Organization.Infrastructure.Data.Entities.Payment>()
                .IgnoreQueryFilters()
                .CountAsync(TestContext.Current.CancellationToken)
        );

        paymentRows.ShouldBe(1);
    }

    [Fact]
    public async Task Update_WhenBankInfoIsOmitted_ShouldDropIt()
    {
        var id = (await CreateAsync()).GetProperty("id").GetGuid();

        using var response = await PutAsync(id, Payload(withBankInfo: false));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await StoredAsync(id)).Payment!.BankInfo.ShouldBeNull();
    }

    [Fact]
    public async Task Update_WhenTransactionDoesNotExist_ShouldReturnNotFound()
    {
        using var response = await PutAsync(Guid.NewGuid(), Payload());

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_WhenPayloadIsInvalid_ShouldReturnBadRequestAndChangeNothing()
    {
        var id = (await CreateAsync()).GetProperty("id").GetGuid();

        using var response = await PutAsync(id, Payload(description: "", amount: 0m));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await StoredAsync(id)).Description.ShouldBe("aluguel");
    }

    [Fact]
    public async Task Update_WithoutAnAuthorizationHeader_ShouldBeRejected()
    {
        var id = (await CreateAsync()).GetProperty("id").GetGuid();
        _client.DefaultRequestHeaders.Authorization = null;

        using var response = await PutAsync(id, Payload(description: "reajustado"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await StoredAsync(id)).Description.ShouldBe("aluguel");
    }
}
