using NSubstitute;
using NSubstitute.ReturnsExtensions;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.CreateTransaction;

public class CreateTransactionHandlerTest
{
    private readonly ITransactionDataSource _dataSource =
        Substitute.For<ITransactionDataSource>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly CreateTransactionHandler _handler;
    private static readonly Guid UserId = Guid.NewGuid();

    public CreateTransactionHandlerTest()
    {
        _handler = new CreateTransactionHandler(_dataSource, _userContext);
    }

    private void AuthenticateUser(Guid? userId = null)
    {
        _userContext.IsAuthenticated.Returns(returnThis: true);
        _userContext.UserId.Returns(userId ?? UserId);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldReturnUnauthorizedFailure()
    {
        _userContext.IsAuthenticated.Returns(returnThis: false);
        var command = TransactionFakers.Command().Generate();

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].Code.ShouldBe(Error.Custom(ErrorCatalog.Unauthorized).Code);
    }

    [Fact]
    public async Task Handle_WhenUserIdIsNull_ShouldReturnUnauthorizedFailure()
    {
        _userContext.IsAuthenticated.Returns(returnThis: true);
        _userContext.UserId.Returns((Guid?)null);
        var command = TransactionFakers.Command().Generate();

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Errors[0].Code.ShouldBe(Error.Custom(ErrorCatalog.Unauthorized).Code);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldNotTouchDataSource()
    {
        _userContext.IsAuthenticated.Returns(returnThis: false);
        var command = TransactionFakers.Command().Generate();

        await _handler.Handle(command, CancellationToken.None);

        await _dataSource
            .DidNotReceiveWithAnyArgs()
            .CreateTransactionAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_WhenTransactionIsCreated_ShouldReturnSuccessWithResponse()
    {
        AuthenticateUser();
        var command = TransactionFakers.Command().Generate();
        var persisted = TransactionFakers.PersistedFrom(command, UserId);
        _dataSource
            .CreateTransactionAsync(
                Arg.Any<TransactionModel>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(persisted);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
        var response = result.Match(
            onSuccess: data => data,
            onFailure: _ =>
                throw new ShouldAssertException(
                    "Esperava sucesso, mas o resultado foi falha."
                )
        );
        response.ShouldNotBeNull();
        response.ShouldBeEquivalentTo(CreateTransactionResponse.FromModel(persisted));
    }

    [Fact]
    public async Task Handle_ShouldMapCommandFieldsIntoTransactionModel()
    {
        AuthenticateUser();
        var command = TransactionFakers.Command().Generate();
        TransactionModel? captured = null;
        _dataSource
            .CreateTransactionAsync(
                Arg.Do<TransactionModel>(m => captured = m),
                Arg.Any<CancellationToken>()
            )
            .Returns(call => call.Arg<TransactionModel>()!);

        await _handler.Handle(command, CancellationToken.None);

        captured.ShouldNotBeNull();
        captured.Type.ShouldBe(command.Type);
        captured.UserId.ShouldBe(UserId);
        captured.Description.ShouldBe(command.Description);
        captured.Date.ShouldBe(command.Date);

        captured.Payment.ShouldNotBeNull();
        var payment = captured.Payment!;
        payment.Amount.ShouldBe(command.Payment.Amount);
        payment.Frequency.ShouldBe(command.Payment.Frequency);
        payment.Installment.ShouldBe(command.Payment.Installment);
        payment.Currency.ShouldBe(command.Payment.Currency);
        payment.Method.ShouldBe(command.Payment.Method);

        payment.BankInfo.ShouldNotBeNull();
        var bankInfo = payment.BankInfo!;
        bankInfo.Name.ShouldBe(command.Payment.BankInfo!.Name);
        bankInfo.Card.ShouldBe(command.Payment.BankInfo!.Card);
    }

    [Fact]
    public async Task Handle_WhenBankInfoIsNull_ShouldCreateTransactionWithoutBankInfo()
    {
        AuthenticateUser();
        var command = TransactionFakers.Command(withBankInfo: false).Generate();

        TransactionModel? captured = null;
        _dataSource
            .CreateTransactionAsync(
                Arg.Do<TransactionModel>(m => captured = m),
                Arg.Any<CancellationToken>()
            )
            .Returns(call => call.Arg<TransactionModel>()!);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        captured.ShouldNotBeNull();
        captured.Payment.ShouldNotBeNull();
        captured.Payment.BankInfo.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationTokenToDataSource()
    {
        AuthenticateUser();
        var command = TransactionFakers.Command().Generate();
        using var cts = new CancellationTokenSource();
        _dataSource
            .CreateTransactionAsync(Arg.Any<TransactionModel>(), cts.Token)
            .Returns(call => call.Arg<TransactionModel>()!);

        await _handler.Handle(command, cts.Token);

        await _dataSource
            .Received(1)
            .CreateTransactionAsync(Arg.Any<TransactionModel>(), cts.Token);
    }

    [Fact]
    public async Task Handle_WhenDataSourceReturnsNull_ShouldReturnUnprocessableFailure()
    {
        AuthenticateUser();
        var command = TransactionFakers.Command().Generate();
        _dataSource
            .CreateTransactionAsync(
                Arg.Any<TransactionModel>(),
                Arg.Any<CancellationToken>()
            )
            .ReturnsNull();

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result
            .Errors[0]
            .Code.ShouldBe(Error.Custom(ErrorCatalog.UnprocessableEntity).Code);
    }
}
