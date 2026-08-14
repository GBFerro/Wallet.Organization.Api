using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Tests.Common;
using User = Wallet.Organization.Infrastructure.Data.Entities.User;

namespace Wallet.Organization.Tests.Integration.Api.Auth;

public sealed class SignUpTest(WalletApiFactory factory)
    : IClassFixture<WalletApiFactory>,
        IAsyncLifetime
{
    private const string Route = "api/auth/sign-up";
    private const string StrongPassword = "Sup3r-S3cretPwd";

    private readonly WalletApiFactory _factory = factory;
    private readonly HttpClient _client = factory.CreateClient();

    public async ValueTask InitializeAsync() => await _factory.ResetAsync();

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }

    private static object Payload(
        string email = "ada@wallet.dev",
        string username = "ada",
        string password = StrongPassword
    ) =>
        new
        {
            email,
            username,
            password,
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

        return await ReadBodyAsync(response);
    }

    private Task<List<User>> StoredUsersAsync() =>
        _factory.QueryAsync(db =>
            db.Users.AsNoTracking()
                .OrderBy(u => u.Email)
                .ToListAsync(TestContext.Current.CancellationToken)
        );

    private Task SeedUserAsync(string email, string username = "existing") =>
        _factory.UseDbAsync(async db =>
        {
            db.Users.Add(
                new User
                {
                    Id = Guid.NewGuid(),
                    Email = email,
                    Username = username,
                    PasswordHash = "HASH",
                    Salt = "0A1B",
                    Role = Role.User,
                    CreatedAt = DateTime.UtcNow,
                }
            );

            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

    [Fact]
    public async Task SignUp_WhenPayloadIsValid_ShouldReturn201WithTheCreatedUser()
    {
        var response = await PostAsync(Payload());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeTrue();
        body.GetProperty("errors").GetArrayLength().ShouldBe(0);
        body.GetProperty("warnings").GetArrayLength().ShouldBe(0);

        var data = body.GetProperty("data");
        data.GetProperty("id").GetGuid().ShouldNotBe(Guid.Empty);
        data.GetProperty("email").GetString().ShouldBe("ada@wallet.dev");
        data.GetProperty("username").GetString().ShouldBe("ada");
        data.GetProperty("role").GetString().ShouldBe(nameof(Role.User));
        data.GetProperty("createdAt").GetDateTime().ShouldNotBe(default);
    }

    [Fact]
    public async Task SignUp_WhenPayloadIsValid_ShouldReturnTheIdThatWasPersisted()
    {
        var response = await PostAsync(Payload());

        var body = await ReadBodyAsync(response);
        var stored = (await StoredUsersAsync()).ShouldHaveSingleItem();

        body.GetProperty("data").GetProperty("id").GetGuid().ShouldBe(stored.Id);
    }

    [Fact]
    public async Task SignUp_WhenPayloadIsValid_ShouldNotLeakCredentialsInTheBody()
    {
        var response = await PostAsync(Payload());

        var raw = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken
        );

        raw.ShouldNotContain(StrongPassword, Case.Insensitive);
        raw.ShouldNotContain("passwordHash", Case.Insensitive);
        raw.ShouldNotContain("salt", Case.Insensitive);
    }

    [Fact]
    public async Task SignUp_WhenPayloadIsValid_ShouldStoreACredentialSignInCanVerify()
    {
        await PostAsync(Payload());

        var stored = (await StoredUsersAsync()).ShouldHaveSingleItem();
        stored.PasswordHash.ShouldNotBe(StrongPassword);
        stored.Salt.ShouldNotBeNullOrWhiteSpace();

        var hasher = _factory.Services.GetRequiredService<IPasswordHasher>();
        hasher
            .VerifyPassword(StrongPassword, stored.PasswordHash, stored.Salt)
            .ShouldBeTrue();
    }

    [Fact]
    public async Task SignUp_WhenPayloadIsValid_ShouldStoreTheRoleAsAString()
    {
        await PostAsync(Payload());

        var role = await _factory.QueryAsync(db =>
            db.Database.SqlQuery<string>($"""SELECT "Role" AS "Value" FROM "Users" """)
                .SingleAsync(TestContext.Current.CancellationToken)
        );

        role.ShouldBe(nameof(Role.User));
    }

    [Fact]
    public async Task SignUp_ShouldTrimTheSubmittedEmailAndUsername()
    {
        var response = await PostAsync(
            Payload(email: "  ada@wallet.dev  ", username: "  ada  ")
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var stored = (await StoredUsersAsync()).ShouldHaveSingleItem();
        stored.Email.ShouldBe("ada@wallet.dev");
        stored.Username.ShouldBe("ada");
    }

    [Fact]
    public async Task SignUp_WhenEmailIsAlreadyRegistered_ShouldReturn409()
    {
        await SeedUserAsync("ada@wallet.dev");

        var response = await PostAsync(Payload(email: "ada@wallet.dev"));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeFalse();
        body.GetProperty("data").ValueKind.ShouldBe(JsonValueKind.Null);

        var errors = body.GetProperty("errors");
        errors.GetArrayLength().ShouldBe(1);
        errors[0]
            .GetProperty("code")
            .GetString()
            .ShouldBe(ErrorCatalog.AuthEmailAlreadyExists);
    }

    [Fact]
    public async Task SignUp_WhenEmailIsAlreadyRegistered_ShouldNotPersistASecondUser()
    {
        await SeedUserAsync("ada@wallet.dev");

        await PostAsync(Payload(email: "ada@wallet.dev"));

        (await StoredUsersAsync()).Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("pt-br", "Este e-mail já está cadastrado.")]
    [InlineData("en-us", "This email is already registered.")]
    public async Task SignUp_WhenEmailIsAlreadyRegistered_ShouldTranslateTheMessage(
        string culture,
        string expectedMessage
    )
    {
        await SeedUserAsync("ada@wallet.dev");

        var body = await PostWithCultureAsync(
            Payload(email: "ada@wallet.dev"),
            culture
        );

        body.GetProperty("errors")[0]
            .GetProperty("message")
            .GetString()
            .ShouldBe(expectedMessage);
    }

    [Fact]
    public async Task SignUp_WhenEmailDiffersOnlyByCasing_ShouldCreateASecondAccount()
    {
        await SeedUserAsync("ada@wallet.dev");

        var response = await PostAsync(Payload(email: "ADA@WALLET.DEV"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await StoredUsersAsync()).Count.ShouldBe(2);
    }

    [Fact]
    public async Task SignUp_WhenUsernameIsAlreadyTaken_ShouldFailOnTheUniqueIndex()
    {
        await SeedUserAsync("grace@wallet.dev", username: "ada");

        var response = await PostAsync(
            Payload(email: "ada@wallet.dev", username: "ada")
        );

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await StoredUsersAsync()).Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("", "ada", StrongPassword, ErrorCatalog.UserEmailRequired)]
    [InlineData("   ", "ada", StrongPassword, ErrorCatalog.UserEmailRequired)]
    [InlineData("not-an-email", "ada", StrongPassword, ErrorCatalog.UserEmailInvalid)]
    [InlineData(
        "ada@wallet.dev",
        "",
        StrongPassword,
        ErrorCatalog.UserUsernameRequired
    )]
    [InlineData(
        "ada@wallet.dev",
        "   ",
        StrongPassword,
        ErrorCatalog.UserUsernameRequired
    )]
    [InlineData("ada@wallet.dev", "ada", "", ErrorCatalog.UserPasswordRequired)]
    [InlineData("ada@wallet.dev", "ada", "Ab1", ErrorCatalog.UserPasswordTooShort)]
    [InlineData(
        "ada@wallet.dev",
        "ada",
        "alllowercase1",
        ErrorCatalog.UserPasswordMissingUppercase
    )]
    [InlineData(
        "ada@wallet.dev",
        "ada",
        "ALLUPPERCASE1",
        ErrorCatalog.UserPasswordMissingLowercase
    )]
    [InlineData(
        "ada@wallet.dev",
        "ada",
        "NoDigitsAtAll",
        ErrorCatalog.UserPasswordMissingDigit
    )]
    public async Task SignUp_WhenAFieldIsInvalid_ShouldReturn400WithTheCatalogCode(
        string email,
        string username,
        string password,
        string expectedCode
    )
    {
        var response = await PostAsync(
            Payload(email: email, username: username, password: password)
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await StoredUsersAsync()).ShouldBeEmpty();

        var body = await ReadBodyAsync(response);
        body.GetProperty("isSuccess").GetBoolean().ShouldBeFalse();
        body.GetProperty("errors")[0]
            .GetProperty("code")
            .GetString()
            .ShouldBe(expectedCode);
    }

    [Theory]
    [InlineData("pt-br", "Informe um e-mail válido.")]
    [InlineData("en-us", "Enter a valid email address.")]
    public async Task SignUp_WhenEmailIsMalformed_ShouldTranslateTheFieldMessage(
        string culture,
        string expectedMessage
    )
    {
        var body = await PostWithCultureAsync(Payload(email: "not-an-email"), culture);

        body.GetProperty("errors")[0]
            .GetProperty("message")
            .GetString()
            .ShouldBe(expectedMessage);
    }

    [Theory]
    [InlineData("pt-br", "A senha deve ter no mínimo 8 caracteres.")]
    [InlineData("en-us", "Password must be at least 8 characters long.")]
    public async Task SignUp_WhenPasswordIsTooShort_ShouldTranslateTheFieldMessage(
        string culture,
        string expectedMessage
    )
    {
        var body = await PostWithCultureAsync(Payload(password: "Ab1"), culture);

        body.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("message").GetString())
            .ShouldContain(expectedMessage);
    }

    [Fact]
    public async Task SignUp_WhenPasswordBreaksSeveralRules_ShouldReportAllOfThemAtOnce()
    {
        var response = await PostAsync(Payload(password: "---"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var body = await ReadBodyAsync(response);
        body.GetProperty("errors").GetArrayLength().ShouldBe(4);
    }

    [Theory]
    [InlineData("""{"username":"ada","password":"Sup3r-S3cretPwd"}""")]
    [InlineData("""{"email":"ada@wallet.dev","password":"Sup3r-S3cretPwd"}""")]
    [InlineData("""{"email":"ada@wallet.dev","username":"ada"}""")]
    [InlineData("{}")]
    [InlineData("{ not json")]
    public async Task SignUp_WhenBodyIsUnusable_ShouldReturn400(string payload)
    {
        using var content = new StringContent(
            payload,
            Encoding.UTF8,
            "application/json"
        );

        using var response = await _client.PostAsync(
            Route,
            content,
            TestContext.Current.CancellationToken
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await StoredUsersAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task SignUp_ShouldBeReachableWithoutAnAuthorizationHeader()
    {
        _client.DefaultRequestHeaders.Authorization = null;

        var response = await PostAsync(Payload());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task SignUp_WhenTwoDistinctEmailsAreSubmitted_ShouldPersistBoth()
    {
        await PostAsync(Payload(email: "ada@wallet.dev", username: "ada"));
        await PostAsync(Payload(email: "grace@wallet.dev", username: "grace"));

        var stored = await StoredUsersAsync();
        stored.Count.ShouldBe(2);
        stored.Select(user => user.Id).Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public async Task SignUp_ShouldRejectVerbsOtherThanPost()
    {
        using var response = await _client.GetAsync(
            Route,
            TestContext.Current.CancellationToken
        );

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }
}
