using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.SignUp;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.SignUp;

public class SignUpHandlerTest
{
    private readonly IAuthDataSource _authDataSource =
        Substitute.For<IAuthDataSource>();
    private readonly IUserDataSource _userDataSource =
        Substitute.For<IUserDataSource>();
    private readonly IPasswordHasher _passwordHasher =
        Substitute.For<IPasswordHasher>();
    private readonly SignUpHandler _handler;

    private const string GeneratedHash = "PBKDF2-HASH";
    private const string GeneratedSalt = "0A1B2CFF";

    public SignUpHandlerTest()
    {
        _passwordHasher
            .Hash(Arg.Any<string>())
            .Returns((Hash: GeneratedHash, Salt: GeneratedSalt));

        _handler = new SignUpHandler(_authDataSource, _userDataSource, _passwordHasher);
    }

    private void EmailIsAlreadyRegistered() =>
        _userDataSource
            .UserExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(returnThis: true);

    private UserModel PersistenceReturns(UserModel persisted)
    {
        _authDataSource
            .SignUpAsync(Arg.Any<UserModel>(), Arg.Any<CancellationToken>())
            .Returns(persisted);
        return persisted;
    }

    private UserModel? _submittedUser;

    private void CaptureSubmittedUser() =>
        _authDataSource
            .SignUpAsync(
                Arg.Do<UserModel>(user => _submittedUser = user),
                Arg.Any<CancellationToken>()
            )
            .Returns(call => call.Arg<UserModel>()!);

    [Fact]
    public async Task Handle_WhenEmailIsAlreadyRegistered_ShouldReturnFailure()
    {
        EmailIsAlreadyRegistered();
        var command = AuthFakers.SignUp().Generate();

        var result = await _handler.Handle(
            command,
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenEmailIsAlreadyRegistered_ShouldReturnAConflictError()
    {
        EmailIsAlreadyRegistered();
        var command = AuthFakers.SignUp().Generate();

        var result = await _handler.Handle(
            command,
            TestContext.Current.CancellationToken
        );

        result.Errors[0].Code.ShouldBe(nameof(ErrorType.Conflict));
        result.Errors[0].Message.ShouldBe(ErrorCatalog.AuthEmailAlreadyExists);
    }

    [Fact]
    public async Task Handle_WhenEmailIsAlreadyRegistered_ShouldNotHashNorPersist()
    {
        EmailIsAlreadyRegistered();
        var command = AuthFakers.SignUp().Generate();

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        await _authDataSource
            .DidNotReceiveWithAnyArgs()
            .SignUpAsync(default!, TestContext.Current.CancellationToken);
        _passwordHasher.DidNotReceiveWithAnyArgs().Hash(default!);
    }

    [Fact]
    public async Task Handle_ShouldCheckAvailabilityOfTheCommandEmail()
    {
        var command = AuthFakers.SignUp().Generate();
        PersistenceReturns(AuthFakers.PersistedFrom(command));

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        await _userDataSource
            .Received(1)
            .UserExistsAsync(command.Email, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenEmailIsFree_ShouldReturnSuccessWithTheResponse()
    {
        var command = AuthFakers.SignUp().Generate();
        var persisted = PersistenceReturns(AuthFakers.PersistedFrom(command));

        var result = await _handler.Handle(
            command,
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
        result.Data.ShouldBeEquivalentTo(SignUpResponse.FromModel(persisted));
    }

    [Fact]
    public async Task Handle_ShouldBuildTheResponseFromThePersistedUserNotTheSubmittedOne()
    {
        var command = AuthFakers.SignUp().Generate();
        var persisted = PersistenceReturns(AuthFakers.PersistedFrom(command));

        var result = await _handler.Handle(
            command,
            TestContext.Current.CancellationToken
        );

        result.Data.Id.ShouldBe(persisted.Id);
        result.Data.CreatedAt.ShouldBe(persisted.CreatedAt);
    }

    [Fact]
    public async Task Handle_ShouldSubmitTheCommandEmailAndUsername()
    {
        var command = AuthFakers.SignUp().Generate();
        CaptureSubmittedUser();

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        _submittedUser.ShouldNotBeNull();
        _submittedUser.Email.ShouldBe(command.Email);
        _submittedUser.Username.ShouldBe(command.Username);
    }

    [Fact]
    public async Task Handle_ShouldHashTheCommandPassword()
    {
        var command = AuthFakers.SignUp().Generate();
        PersistenceReturns(AuthFakers.PersistedFrom(command));

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        _passwordHasher.Received(1).Hash(command.Password);
    }

    [Fact]
    public async Task Handle_ShouldSubmitTheHashNeverThePlainTextPassword()
    {
        var command = AuthFakers.SignUp().Generate();
        CaptureSubmittedUser();

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        _submittedUser.ShouldNotBeNull();
        _submittedUser.PasswordHash.ShouldBe(GeneratedHash);
        _submittedUser.PasswordHash.ShouldNotBe(command.Password);
    }

    [Fact]
    public async Task Handle_ShouldSubmitTheSaltTheHasherProducedUntouched()
    {
        var command = AuthFakers.SignUp().Generate();
        CaptureSubmittedUser();

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        _submittedUser.ShouldNotBeNull();
        _submittedUser.Salt.ShouldBe(GeneratedSalt);
    }

    [Fact]
    public async Task Handle_ShouldAlwaysSubmitTheUserRole()
    {
        var command = AuthFakers.SignUp().Generate();
        CaptureSubmittedUser();

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        _submittedUser.ShouldNotBeNull();
        _submittedUser.Role.ShouldBe(Role.User);
    }

    [Fact]
    public async Task Handle_ShouldSubmitAUserWithAGeneratedId()
    {
        var command = AuthFakers.SignUp().Generate();
        CaptureSubmittedUser();

        await _handler.Handle(command, TestContext.Current.CancellationToken);

        _submittedUser.ShouldNotBeNull();
        _submittedUser.Id.ShouldNotBe(Guid.Empty);
    }

    [Theory]
    [InlineData("", "ada")]
    [InlineData("   ", "ada")]
    [InlineData("ada@wallet.dev", "")]
    [InlineData("ada@wallet.dev", "   ")]
    public async Task Handle_WhenAFieldIsBlank_ShouldThrowSinceGuardingIsTheValidatorsJob(
        string email,
        string username
    )
    {
        var command = AuthFakers.SignUp().Generate();
        command.Email = email;
        command.Username = username;

        await Should.ThrowAsync<ArgumentException>(async () =>
            await _handler.Handle(command, TestContext.Current.CancellationToken)
        );

        await _authDataSource
            .DidNotReceiveWithAnyArgs()
            .SignUpAsync(default!, TestContext.Current.CancellationToken);
    }
}
