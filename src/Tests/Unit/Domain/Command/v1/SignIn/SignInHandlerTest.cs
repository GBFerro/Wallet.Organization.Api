using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Services.v1.Security;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.SignIn;

public sealed class SignInHandlerTest
{
    private const string Password = "Str0ngPassword";
    private const string AccessToken = "ACCESS";
    private const string RefreshToken = "REFRESH";

    private static readonly DateTimeOffset Now = new(
        2026,
        8,
        12,
        9,
        0,
        0,
        TimeSpan.Zero
    );

    private readonly IAuthDataSource _authDataSource =
        Substitute.For<IAuthDataSource>();
    private readonly IRefreshTokenSessionDataSource _sessions =
        Substitute.For<IRefreshTokenSessionDataSource>();
    private readonly IPasswordHasher _passwordHasher =
        Substitute.For<IPasswordHasher>();
    private readonly IJwtService _jwtService = Substitute.For<IJwtService>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly UserModel _user = JwtBuilders.User();
    private readonly SignInHandler _handler;

    public SignInHandlerTest()
    {
        _clock.GetUtcNow().Returns(Now);

        _authDataSource
            .FindUserByEmailAsync(_user.Email, Arg.Any<CancellationToken>())
            .Returns(_user);

        _passwordHasher
            .VerifyPassword(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(returnThis: true);

        _jwtService
            .Issue(Arg.Any<UserModel>(), Arg.Any<Guid>())
            .Returns(
                AuthTokens.Create(
                    AccessToken,
                    RefreshToken,
                    Now.UtcDateTime.AddDays(JwtBuilders.RefreshTokenDays)
                )
            );

        _handler = new SignInHandler(
            _authDataSource,
            _sessions,
            _passwordHasher,
            _jwtService,
            _clock
        );
    }

    private Task<Result<SignInResponse>> Act() =>
        _handler.Handle(
            new SignInCommand { Email = _user.Email, Password = Password },
            TestContext.Current.CancellationToken
        );

    [Fact]
    public async Task Handle_WhenCredentialsAreValid_ShouldOpenARefreshSession()
    {
        await Act();

        await _sessions
            .Received(1)
            .StartAsync(
                Arg.Is<RefreshTokenSessionModel>(s =>
                    s.UserId == _user.Id
                    && s.TokenHash == RefreshTokenHasher.Hash(RefreshToken)
                    && s.CreatedAt == Now.UtcDateTime
                ),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_ShouldOpenTheSessionUnderTheIdItIssuedTheTokensWith()
    {
        await Act();

        var issuedUnder = (Guid)_jwtService.ReceivedCalls().Single().GetArguments()[1]!;

        await _sessions
            .Received(1)
            .StartAsync(
                Arg.Is<RefreshTokenSessionModel>(s => s.SessionId == issuedUnder),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_ShouldGiveEachSignInItsOwnSession()
    {
        await Act();
        await Act();

        var sessions = _jwtService
            .ReceivedCalls()
            .Select(call => (Guid)call.GetArguments()[1]!)
            .ToList();

        sessions[0].ShouldNotBe(sessions[1]);
    }

    [Fact]
    public async Task Handle_WhenPasswordDoesNotMatch_ShouldNotOpenASession()
    {
        _passwordHasher
            .VerifyPassword(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(returnThis: false);

        var result = await Act();

        result.Errors[0].Code.ShouldBe(nameof(ErrorType.Unauthorized));
        result.Errors[0].Message.ShouldBe(ErrorCatalog.AuthInvalidCredentials);
        await _sessions
            .DidNotReceiveWithAnyArgs()
            .StartAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotRegistered_ShouldNotOpenASession()
    {
        _authDataSource
            .FindUserByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((UserModel?)null);

        var result = await Act();

        result.Errors[0].Message.ShouldBe(ErrorCatalog.AuthUserNotRegistered);
        await _sessions
            .DidNotReceiveWithAnyArgs()
            .StartAsync(default!, TestContext.Current.CancellationToken);
    }
}
