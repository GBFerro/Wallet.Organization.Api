using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Tests.Common;
using BankEntity = Wallet.Organization.Infrastructure.Data.Entities.Bank;
using PaymentEntity = Wallet.Organization.Infrastructure.Data.Entities.Payment;
using TransactionEntity = Wallet.Organization.Infrastructure.Data.Entities.Transaction;
using UserEntity = Wallet.Organization.Infrastructure.Data.Entities.User;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class SearchTransactionTest(WalletApiFactory factory)
    : IClassFixture<WalletApiFactory>,
        IAsyncLifetime
{
    private const string Route = "api/transactions";
    private const string SignUpRoute = "api/auth/sign-up";
    private const string SignInRoute = "api/auth/sign-in";
    private const string StrongPassword = "Sup3r-S3cretPwd";
    private const string EmptyWarningCode = "Transactions.Empty";
    private const string EmptyWarningKey = "error.transactions.empty";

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

    private static async Task<JsonElement> ReadBodyAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken
        );

        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private Task<HttpResponseMessage> GetAsync(string url) =>
        _client.GetAsync(url, TestContext.Current.CancellationToken);

    private Task<Guid> SeedOtherUserAsync()
    {
        var otherUserId = Guid.NewGuid();

        return _factory
            .UseDbAsync(async db =>
            {
                db.Users.Add(
                    new UserEntity
                    {
                        Id = otherUserId,
                        Email = "grace@wallet.dev",
                        Username = "grace",
                        PasswordHash = "HASH",
                        Salt = "0A1B",
                        Role = Role.User,
                        CreatedAt = DateTime.UtcNow,
                    }
                );

                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            })
            .ContinueWith(_ => otherUserId, TaskScheduler.Default);
    }

    private Task<Guid> SeedTransactionAsync(
        Guid? userId = null,
        TransactionType type = TransactionType.Expense,
        PaymentMethodType method = PaymentMethodType.Pix,
        string description = "seeded",
        bool withBankInfo = true
    )
    {
        var transactionId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();

        return _factory
            .UseDbAsync(async db =>
            {
                db.Transactions.Add(
                    new TransactionEntity
                    {
                        Id = transactionId,
                        UserId = userId ?? _userId,
                        PaymentId = paymentId,
                        Type = type,
                        Description = description,
                        Date = TransactionDate,
                        Payment = new PaymentEntity
                        {
                            Id = paymentId,
                            TransactionId = transactionId,
                            Amount = 149.90m,
                            Frequency = RecurrenceType.Monthly,
                            Installment = 3,
                            Currency = "BRL",
                            Method = method,
                            BankInfo = withBankInfo
                                ? new BankEntity
                                {
                                    Id = Guid.NewGuid(),
                                    PaymentId = paymentId,
                                    Name = "Nubank",
                                    Card = CardType.Virtual,
                                }
                                : null,
                        },
                    }
                );

                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            })
            .ContinueWith(_ => transactionId, TaskScheduler.Default);
    }

    private static List<string> DescriptionsOf(JsonElement body) =>
        [
            .. body.GetProperty("data")
                .EnumerateArray()
                .Select(item => item.GetProperty("description").GetString()!),
        ];

    [Fact]
    public async Task SearchTransactions_WhenAuthenticated_ShouldReturnOnlyTheCallersTransactions()
    {
        var otherUserId = await SeedOtherUserAsync();
        await SeedTransactionAsync(description: "mine");
        await SeedTransactionAsync(userId: otherUserId, description: "theirs");

        using var response = await GetAsync(Route);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DescriptionsOf(await ReadBodyAsync(response)).ShouldBe(["mine"]);
    }

    [Fact]
    public async Task SearchTransactions_WhenNothingMatches_ShouldReturn200WithTheEmptyWarning()
    {
        using var response = await GetAsync(Route);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeTrue();
        body.GetProperty("data").GetArrayLength().ShouldBe(0);
        body.GetProperty("errors").GetArrayLength().ShouldBe(0);

        var warnings = body.GetProperty("warnings");
        warnings.GetArrayLength().ShouldBe(1);
        warnings[0].GetProperty("code").GetString().ShouldBe(EmptyWarningCode);
        warnings[0].GetProperty("message").GetString().ShouldNotBe(EmptyWarningKey);
    }

    [Fact]
    public async Task SearchTransactions_WhenFilteringByType_ShouldReturnOnlyThatType()
    {
        await SeedTransactionAsync(type: TransactionType.Income, description: "salary");
        await SeedTransactionAsync(
            type: TransactionType.Expense,
            description: "groceries"
        );

        using var response = await GetAsync(
            $"{Route}?type={nameof(TransactionType.Income)}"
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DescriptionsOf(await ReadBodyAsync(response)).ShouldBe(["salary"]);
    }

    [Fact]
    public async Task SearchTransactions_WhenFilteringByPaymentMethod_ShouldReturnOnlyThatMethod()
    {
        await SeedTransactionAsync(
            method: PaymentMethodType.Pix,
            description: "by-pix"
        );
        await SeedTransactionAsync(
            method: PaymentMethodType.CreditCard,
            description: "by-card"
        );

        using var response = await GetAsync(
            $"{Route}?paymentType={nameof(PaymentMethodType.CreditCard)}"
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DescriptionsOf(await ReadBodyAsync(response)).ShouldBe(["by-card"]);
    }

    [Fact]
    public async Task SearchTransactions_ShouldSerializeThePaymentWithItsBankInfo()
    {
        await SeedTransactionAsync();

        using var response = await GetAsync(Route);

        var body = await ReadBodyAsync(response);
        var payment = body.GetProperty("data")[0].GetProperty("payment");

        payment.GetProperty("amount").GetDecimal().ShouldBe(149.90m);
        payment.GetProperty("currency").GetString().ShouldBe("BRL");
        payment.GetProperty("installment").GetInt32().ShouldBe(3);
        payment
            .GetProperty("bankInfo")
            .GetProperty("name")
            .GetString()
            .ShouldBe("Nubank");
    }

    [Fact]
    public async Task SearchTransactions_WhenPaymentHasNoBankInfo_ShouldSerializeBankInfoAsNull()
    {
        await SeedTransactionAsync(withBankInfo: false);

        using var response = await GetAsync(Route);

        var body = await ReadBodyAsync(response);
        body.GetProperty("data")[0]
            .GetProperty("payment")
            .GetProperty("bankInfo")
            .ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task SearchTransactions_WhenAnonymous_ShouldReturn401()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.GetAsync(
            Route,
            TestContext.Current.CancellationToken
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SearchTransactionById_WhenTransactionExists_ShouldReturn200WithIt()
    {
        var transactionId = await SeedTransactionAsync(description: "rent");

        using var response = await GetAsync($"{Route}/{transactionId}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var data = (await ReadBodyAsync(response)).GetProperty("data");
        data.GetProperty("id").GetGuid().ShouldBe(transactionId);
        data.GetProperty("description").GetString().ShouldBe("rent");
        data.GetProperty("date").GetString().ShouldBe("2026-03-04");
    }

    [Fact]
    public async Task SearchTransactionById_WhenTransactionBelongsToAnotherUser_ShouldReturn404()
    {
        var otherUserId = await SeedOtherUserAsync();
        var transactionId = await SeedTransactionAsync(userId: otherUserId);

        using var response = await GetAsync($"{Route}/{transactionId}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SearchTransactionById_WhenIdIsUnknown_ShouldReturn404WithTheNotFoundError()
    {
        using var response = await GetAsync($"{Route}/{Guid.NewGuid()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeFalse();

        var errors = body.GetProperty("errors");
        errors.GetArrayLength().ShouldBe(1);
        errors[0]
            .GetProperty("code")
            .GetString()
            .ShouldBe(ErrorCatalog.TransactionNotFound);
    }

    [Fact]
    public async Task SearchTransactionById_WhenIdIsNotAGuid_ShouldReturn400()
    {
        using var response = await GetAsync($"{Route}/not-a-guid");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
