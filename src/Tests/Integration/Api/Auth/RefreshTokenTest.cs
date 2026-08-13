using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Wallet.Organization.Domain.Services.v1.Security;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Auth;

public sealed class RefreshTokenTest(WalletApiFactory factory)
    : IClassFixture<WalletApiFactory>,
        IAsyncLifetime
{
    private const string SignUpRoute = "api/auth/sign-up";
    private const string SignInRoute = "api/auth/sign-in";
    private const string RefreshRoute = "api/auth/refresh-token";
    private const string Email = "ada@wallet.dev";
    private const string StrongPassword = "Sup3r-S3cretPwd";

    private readonly WalletApiFactory _factory = factory;
    private readonly HttpClient _client = factory.CreateClient();

    public async ValueTask InitializeAsync() => await _factory.ResetAsync();

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken
        );

        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private async Task<string> SignInAsync()
    {
        using var signUp = await _client.PostAsJsonAsync(
            SignUpRoute,
            new
            {
                email = Email,
                username = "ada",
                password = StrongPassword,
            },
            TestContext.Current.CancellationToken
        );
        signUp.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var signIn = await _client.PostAsJsonAsync(
            SignInRoute,
            new { email = Email, password = StrongPassword },
            TestContext.Current.CancellationToken
        );
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await ReadBodyAsync(signIn))
            .GetProperty("data")
            .GetProperty("refreshToken")
            .GetString()!;
    }

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        _client.PostAsJsonAsync(
            RefreshRoute,
            new { refreshToken },
            TestContext.Current.CancellationToken
        );

    private Task<int> SessionCountAsync() =>
        _factory.QueryAsync(db => db.RefreshTokenSessions.CountAsync());

    private Task<bool> IsConsumedAsync(string refreshToken) =>
        _factory.QueryAsync(db =>
            db.RefreshTokenSessions.Where(s =>
                    s.TokenHash == RefreshTokenHasher.Hash(refreshToken)
                )
                .Select(s => s.ConsumedAt != null)
                .SingleAsync()
        );

    [Fact]
    public async Task SignIn_ShouldStoreTheRefreshTokenHashedNeverInPlainText()
    {
        var refreshToken = await SignInAsync();

        var stored = await _factory.QueryAsync(db =>
            db.RefreshTokenSessions.Select(s => s.TokenHash).SingleAsync()
        );

        stored.ShouldBe(RefreshTokenHasher.Hash(refreshToken));
        stored.ShouldNotBe(refreshToken);
    }

    [Fact]
    public async Task Refresh_WhenTokenIsCurrent_ShouldReturnANewPair()
    {
        var refreshToken = await SignInAsync();

        using var response = await RefreshAsync(refreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var data = (await ReadBodyAsync(response)).GetProperty("data");

        data.GetProperty("accessToken").GetString().ShouldNotBeNullOrWhiteSpace();
        data.GetProperty("refreshToken").GetString().ShouldNotBe(refreshToken);
        data.GetProperty("email").GetString().ShouldBe(Email);
    }

    [Fact]
    public async Task Refresh_ShouldConsumeTheOldTokenAndStoreTheNewOne()
    {
        var refreshToken = await SignInAsync();

        using var response = await RefreshAsync(refreshToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await SessionCountAsync()).ShouldBe(2);
        (await IsConsumedAsync(refreshToken)).ShouldBeTrue();
    }

    [Fact]
    public async Task Refresh_ShouldKeepTheRotatedTokenInTheSameFamily()
    {
        var refreshToken = await SignInAsync();

        using var response = await RefreshAsync(refreshToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var families = await _factory.QueryAsync(db =>
            db.RefreshTokenSessions.Select(s => s.SessionId).Distinct().CountAsync()
        );

        families.ShouldBe(1);
    }

    [Fact]
    public async Task Refresh_WhenTheSameTokenIsReplayed_ShouldBeRejected()
    {
        var refreshToken = await SignInAsync();

        using var first = await RefreshAsync(refreshToken);
        first.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var replay = await RefreshAsync(refreshToken);

        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WhenAReplayIsDetected_ShouldRevokeTheWholeFamily()
    {
        var stolen = await SignInAsync();

        using var rotated = await RefreshAsync(stolen);
        var current = (await ReadBodyAsync(rotated))
            .GetProperty("data")
            .GetProperty("refreshToken")
            .GetString()!;

        using var replay = await RefreshAsync(stolen);
        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var afterRevocation = await RefreshAsync(current);

        afterRevocation.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WhenTokenWasNeverIssuedHere_ShouldBeRejected()
    {
        var refreshToken = await SignInAsync();

        await _factory.UseDbAsync(db =>
            db.Database.ExecuteSqlRawAsync("""DELETE FROM "RefreshTokenSessions";""")
        );

        using var response = await RefreshAsync(refreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WhenTokenIsGarbage_ShouldBeRejectedWithoutA500()
    {
        using var response = await RefreshAsync("aaa.bbb.ccc");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
