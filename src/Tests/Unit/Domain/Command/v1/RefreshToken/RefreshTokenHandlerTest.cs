using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.RefreshToken;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Services.v1.Security;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.RefreshToken;

public sealed class RefreshTokenHandlerTest
{
    private const string SubmittedToken = "the-submitted-refresh-token";
    private const string NewAccessToken = "NEW-ACCESS";
    private const string NewRefreshToken = "NEW-REFRESH";

    private static readonly Guid Session = Guid.Parse(
        "99999999-8888-7777-6666-555555555555"
    );

    private static readonly DateTimeOffset Now = new(
        2026,
        8,
        12,
        9,
        0,
        0,
        TimeSpan.Zero
    );

    private static DateTime UtcNow => Now.UtcDateTime;

    private static string SubmittedHash => RefreshTokenHasher.Hash(SubmittedToken);

    private readonly IAuthDataSource _authDataSource =
        Substitute.For<IAuthDataSource>();
    private readonly IRefreshTokenSessionDataSource _sessions =
        Substitute.For<IRefreshTokenSessionDataSource>();
    private readonly IJwtService _jwtService = Substitute.For<IJwtService>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly UserModel _user = JwtBuilders.User();
    private readonly RefreshTokenHandler _handler;

    public RefreshTokenHandlerTest()
    {
        _clock.GetUtcNow().Returns(Now);

        _jwtService
            .ValidateRefreshToken(Arg.Any<string>())
            .Returns(new RefreshTokenPrincipal(_user.Email, Session));

        _jwtService
            .Issue(Arg.Any<UserModel>(), Arg.Any<Guid>())
            .Returns(
                AuthTokens.Create(
                    NewAccessToken,
                    NewRefreshToken,
                    UtcNow.AddDays(JwtBuilders.RefreshTokenDays)
                )
            );

        _authDataSource
            .FindUserByEmailAsync(_user.Email, Arg.Any<CancellationToken>())
            .Returns(_user);

        _handler = new RefreshTokenHandler(
            _authDataSource,
            _sessions,
            _jwtService,
            _clock
        );
    }

    private static RefreshTokenCommand Command() =>
        new() { RefreshToken = SubmittedToken };

    private Task<Result<RefreshTokenResponse>> Act() =>
        _handler.Handle(Command(), TestContext.Current.CancellationToken);

    private void StoredSessionIs(RefreshTokenSessionModel? session) =>
        _sessions
            .FindByTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(session);

    private RefreshTokenSessionModel ActiveSession()
    {
        var session = JwtBuilders.Session(
            userId: _user.Id,
            sessionId: Session,
            tokenHash: SubmittedHash,
            createdAt: UtcNow.AddDays(-1)
        );

        StoredSessionIs(session);
        return session;
    }

    private void ConsumedSession() =>
        StoredSessionIs(
            JwtBuilders.Session(
                userId: _user.Id,
                sessionId: Session,
                tokenHash: SubmittedHash,
                createdAt: UtcNow.AddDays(-1),
                consumedAt: UtcNow.AddHours(-2)
            )
        );

    private static void ShouldFailWith(
        Result<RefreshTokenResponse> result,
        string messageKey
    )
    {
        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.Unauthorized));
        result.Errors[0].Message.ShouldBe(messageKey);
    }

    [Fact]
    public async Task Handle_ShouldLookTheSessionUpByHashNeverByTheRawToken()
    {
        ActiveSession();

        await Act();

        await _sessions
            .Received(1)
            .FindByTokenHashAsync(SubmittedHash, Arg.Any<CancellationToken>());
        await _sessions
            .DidNotReceive()
            .FindByTokenHashAsync(SubmittedToken, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSessionIsActive_ShouldReturnTheNewlyIssuedPair()
    {
        ActiveSession();

        var result = await Act();

        result.IsSuccess.ShouldBeTrue();
        result.Data.AccessToken.ShouldBe(NewAccessToken);
        result.Data.RefreshToken.ShouldBe(NewRefreshToken);
    }

    [Fact]
    public async Task Handle_WhenSessionIsActive_ShouldConsumeTheOldTokenAndStoreTheNew()
    {
        var session = ActiveSession();

        await Act();

        await _sessions
            .Received(1)
            .RotateAsync(
                Arg.Is<RefreshTokenSessionModel>(s =>
                    s.Id == session.Id && s.ConsumedAt == UtcNow
                ),
                Arg.Is<RefreshTokenSessionModel>(s =>
                    s.TokenHash == RefreshTokenHasher.Hash(NewRefreshToken)
                    && s.SessionId == Session
                    && s.UserId == _user.Id
                ),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_ShouldNeverStoreTheRefreshTokenItself()
    {
        ActiveSession();

        await Act();

        await _sessions
            .Received(1)
            .RotateAsync(
                Arg.Any<RefreshTokenSessionModel>(),
                Arg.Is<RefreshTokenSessionModel>(s => s.TokenHash != NewRefreshToken),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_ShouldKeepTheRotatedTokenInTheSameSessionFamily()
    {
        ActiveSession();

        await Act();

        _jwtService.Received(1).Issue(_user, Session);
    }

    [Fact]
    public async Task Handle_WhenTokenWasAlreadyConsumed_ShouldRevokeTheWholeFamily()
    {
        ConsumedSession();

        await Act();

        await _sessions
            .Received(1)
            .RevokeFamilyAsync(Session, UtcNow, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTokenWasAlreadyConsumed_ShouldReportTheReuse()
    {
        ConsumedSession();

        ShouldFailWith(await Act(), ErrorCatalog.AuthRefreshTokenReused);
    }

    [Fact]
    public async Task Handle_WhenTokenWasAlreadyConsumed_ShouldNotIssueAnything()
    {
        ConsumedSession();

        await Act();

        _jwtService.DidNotReceiveWithAnyArgs().Issue(default!, default);
        await _sessions
            .DidNotReceiveWithAnyArgs()
            .RotateAsync(default!, default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_WhenSessionWasRevoked_ShouldRejectWithoutReissuing()
    {
        StoredSessionIs(
            JwtBuilders.Session(
                userId: _user.Id,
                sessionId: Session,
                tokenHash: SubmittedHash,
                createdAt: UtcNow.AddDays(-1),
                revokedAt: UtcNow.AddMinutes(-5)
            )
        );

        ShouldFailWith(await Act(), ErrorCatalog.AuthInvalidRefreshToken);
        _jwtService.DidNotReceiveWithAnyArgs().Issue(default!, default);
    }

    [Fact]
    public async Task Handle_WhenSessionHasExpired_ShouldRejectWithoutReissuing()
    {
        StoredSessionIs(
            JwtBuilders.Session(
                userId: _user.Id,
                sessionId: Session,
                tokenHash: SubmittedHash,
                createdAt: UtcNow.AddDays(-30),
                expiresAt: UtcNow.AddMinutes(-1)
            )
        );

        ShouldFailWith(await Act(), ErrorCatalog.AuthInvalidRefreshToken);
        _jwtService.DidNotReceiveWithAnyArgs().Issue(default!, default);
    }

    [Fact]
    public async Task Handle_WhenTokenIsSignedButUnknownToTheStore_ShouldReject()
    {
        StoredSessionIs(null);

        ShouldFailWith(await Act(), ErrorCatalog.AuthInvalidRefreshToken);
    }

    [Fact]
    public async Task Handle_WhenJwtIsRejected_ShouldNotEvenQueryTheStore()
    {
        _jwtService
            .ValidateRefreshToken(Arg.Any<string>())
            .Returns((RefreshTokenPrincipal?)null);

        ShouldFailWith(await Act(), ErrorCatalog.AuthInvalidRefreshToken);

        await _sessions
            .DidNotReceiveWithAnyArgs()
            .FindByTokenHashAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_WhenUserNoLongerExists_ShouldRejectWithoutRotating()
    {
        ActiveSession();
        _authDataSource
            .FindUserByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((UserModel?)null);

        ShouldFailWith(await Act(), ErrorCatalog.AuthUserNotFound);

        await _sessions
            .DidNotReceiveWithAnyArgs()
            .RotateAsync(default!, default!, TestContext.Current.CancellationToken);
    }
}
