using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.RefreshToken;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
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

    private readonly IAuthDataSource _authDataSource =
        Substitute.For<IAuthDataSource>();
    private readonly IJwtService _jwtService = Substitute.For<IJwtService>();
    private readonly RefreshTokenHandler _handler;

    public RefreshTokenHandlerTest()
    {
        _jwtService
            .Issue(Arg.Any<UserModel>(), Arg.Any<Guid>())
            .Returns(AuthTokens.Create(NewAccessToken, NewRefreshToken));

        _handler = new RefreshTokenHandler(_authDataSource, _jwtService);
    }

    private static RefreshTokenCommand Command(string token = SubmittedToken) =>
        new() { RefreshToken = token };

    private void TokenIsValidFor(UserModel user)
    {
        _jwtService
            .ValidateRefreshToken(Arg.Any<string>())
            .Returns(new RefreshTokenPrincipal(user.Email, Session));

        _authDataSource
            .FindUserByEmailAsync(user.Email, Arg.Any<CancellationToken>())
            .Returns(user);
    }

    private void TokenIsRejected() =>
        _jwtService
            .ValidateRefreshToken(Arg.Any<string>())
            .Returns((RefreshTokenPrincipal?)null);

    private void TokenIsValidButUserIsGone()
    {
        _jwtService
            .ValidateRefreshToken(Arg.Any<string>())
            .Returns(new RefreshTokenPrincipal("ghost@wallet.dev", Session));

        _authDataSource
            .FindUserByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((UserModel?)null);
    }

    [Fact]
    public async Task Handle_ShouldValidateTheSubmittedToken()
    {
        TokenIsValidFor(JwtBuilders.User());

        await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        _jwtService.Received(1).ValidateRefreshToken(SubmittedToken);
    }

    [Fact]
    public async Task Handle_WhenTokenIsValid_ShouldReturnTheNewlyIssuedPair()
    {
        TokenIsValidFor(JwtBuilders.User());

        var result = await _handler.Handle(
            Command(),
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeTrue();
        result.Data.AccessToken.ShouldBe(NewAccessToken);
        result.Data.RefreshToken.ShouldBe(NewRefreshToken);
    }

    [Fact]
    public async Task Handle_WhenTokenIsValid_ShouldFillTheResponseFromTheStoredUser()
    {
        var user = JwtBuilders.User(email: "ada@wallet.dev", username: "ada");
        TokenIsValidFor(user);

        var result = await _handler.Handle(
            Command(),
            TestContext.Current.CancellationToken
        );

        result.Data.Email.ShouldBe(user.Email);
        result.Data.Username.ShouldBe(user.Username);
    }

    [Fact]
    public async Task Handle_ShouldReissueUnderTheSessionCarriedByTheToken()
    {
        var user = JwtBuilders.User();
        TokenIsValidFor(user);

        await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        _jwtService.Received(1).Issue(user, Session);
    }

    [Fact]
    public async Task Handle_ShouldLookTheUserUpByTheEmailInsideTheToken()
    {
        var user = JwtBuilders.User(email: "ada@wallet.dev");
        TokenIsValidFor(user);

        await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        await _authDataSource
            .Received(1)
            .FindUserByEmailAsync(user.Email, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTokenIsRejected_ShouldReturnUnauthorizedFailure()
    {
        TokenIsRejected();

        var result = await _handler.Handle(
            Command(),
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.Unauthorized));
        result.Errors[0].Message.ShouldBe(ErrorCatalog.AuthInvalidRefreshToken);
    }

    [Fact]
    public async Task Handle_WhenTokenIsRejected_ShouldNotTouchThePersistenceNorReissue()
    {
        TokenIsRejected();

        await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        await _authDataSource
            .DidNotReceiveWithAnyArgs()
            .FindUserByEmailAsync(default!, TestContext.Current.CancellationToken);
        _jwtService.DidNotReceiveWithAnyArgs().Issue(default!, default);
    }

    [Fact]
    public async Task Handle_WhenUserNoLongerExists_ShouldReturnUnauthorizedFailure()
    {
        TokenIsValidButUserIsGone();

        var result = await _handler.Handle(
            Command(),
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeFalse();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.Unauthorized));
        result.Errors[0].Message.ShouldBe(ErrorCatalog.AuthUserNotFound);
    }

    [Fact]
    public async Task Handle_WhenUserNoLongerExists_ShouldNotIssueAnyToken()
    {
        TokenIsValidButUserIsGone();

        await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        _jwtService.DidNotReceiveWithAnyArgs().Issue(default!, default);
    }
}
