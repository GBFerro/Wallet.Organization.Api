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

public sealed class CreateTransactionHandlerTest
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly ITransactionDataSource _dataSource =
        Substitute.For<ITransactionDataSource>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly CreateTransactionHandler _sut;

    public CreateTransactionHandlerTest() =>
        _sut = new CreateTransactionHandler(_dataSource, _userContext);

    private void AuthenticateUser(Guid? userId = null)
    {
        _userContext.IsAuthenticated.Returns(returnThis: true);
        _userContext.UserId.Returns(userId ?? UserId);
    }

    private void DataSourceReturns(TransactionModel persisted) =>
        _dataSource
            .CreateTransactionAsync(
                Arg.Any<TransactionModel>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(persisted);

    private void DataSourceReturnsNothing() =>
        _dataSource
            .CreateTransactionAsync(
                Arg.Any<TransactionModel>(),
                Arg.Any<CancellationToken>()
            )
            .ReturnsNull();

    private TransactionModel? _submittedTransaction;

    private void CaptureSubmittedTransaction() =>
        _dataSource
            .CreateTransactionAsync(
                Arg.Do<TransactionModel>(model => _submittedTransaction = model),
                Arg.Any<CancellationToken>()
            )
            .Returns(call => call.Arg<TransactionModel>()!);

    private Task<Result<CreateTransactionResponse>> HandleAsync(
        CreateTransactionCommand command
    ) => _sut.Handle(command, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldReturnUnauthorizedFailure()
    {
        _userContext.IsAuthenticated.Returns(returnThis: false);

        var result = await HandleAsync(TransactionFakers.Command().Generate());

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].Type.ShouldBe(nameof(ErrorType.Unauthorized));
        result.Errors[0].Code.ShouldBe(ErrorCatalog.Unauthorized);
    }

    [Fact]
    public async Task Handle_WhenUserIdIsNull_ShouldReturnUnauthorizedFailure()
    {
        _userContext.IsAuthenticated.Returns(returnThis: true);
        _userContext.UserId.Returns((Guid?)null);

        var result = await HandleAsync(TransactionFakers.Command().Generate());

        result.IsSuccess.ShouldBeFalse();
        result.Errors[0].Type.ShouldBe(nameof(ErrorType.Unauthorized));
        result.Errors[0].Code.ShouldBe(ErrorCatalog.Unauthorized);
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldNotTouchDataSource()
    {
        _userContext.IsAuthenticated.Returns(returnThis: false);

        await HandleAsync(TransactionFakers.Command().Generate());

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
        DataSourceReturns(persisted);

        var result = await HandleAsync(command);

        result.IsSuccess.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
        result.Data.ShouldBeEquivalentTo(
            CreateTransactionResponse.FromModel(persisted)
        );
    }

    [Fact]
    public async Task Handle_ShouldMapCommandFieldsIntoTransactionModel()
    {
        AuthenticateUser();
        CaptureSubmittedTransaction();
        var command = TransactionFakers.Command().Generate();

        await HandleAsync(command);

        _submittedTransaction.ShouldNotBeNull();
        _submittedTransaction.Type.ShouldBe(command.Type);
        _submittedTransaction.UserId.ShouldBe(UserId);
        _submittedTransaction.Description.ShouldBe(command.Description);
        _submittedTransaction.Date.ShouldBe(command.Date);

        var payment = _submittedTransaction.Payment.ShouldNotBeNull();
        payment.Amount.ShouldBe(command.Payment.Amount);
        payment.Frequency.ShouldBe(command.Payment.Frequency);
        payment.Installment.ShouldBe(command.Payment.Installment);
        payment.Currency.ShouldBe(command.Payment.Currency);
        payment.Method.ShouldBe(command.Payment.Method);

        var bankInfo = payment.BankInfo.ShouldNotBeNull();
        bankInfo.Name.ShouldBe(command.Payment.BankInfo!.Name);
        bankInfo.Card.ShouldBe(command.Payment.BankInfo!.Card);
    }

    [Fact]
    public async Task Handle_WhenBankInfoIsNull_ShouldCreateTransactionWithoutBankInfo()
    {
        AuthenticateUser();
        CaptureSubmittedTransaction();

        var result = await HandleAsync(
            TransactionFakers.Command(withBankInfo: false).Generate()
        );

        result.IsSuccess.ShouldBeTrue();
        _submittedTransaction.ShouldNotBeNull();
        _submittedTransaction.Payment.ShouldNotBeNull().BankInfo.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationTokenToDataSource()
    {
        AuthenticateUser();
        CaptureSubmittedTransaction();
        using var cts = new CancellationTokenSource();

        await _sut.Handle(TransactionFakers.Command().Generate(), cts.Token);

        await _dataSource
            .Received(1)
            .CreateTransactionAsync(Arg.Any<TransactionModel>(), cts.Token);
    }

    [Fact]
    public async Task Handle_WhenDataSourceReturnsNull_ShouldReturnUnprocessableFailure()
    {
        AuthenticateUser();
        DataSourceReturnsNothing();

        var result = await HandleAsync(TransactionFakers.Command().Generate());

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].Type.ShouldBe(nameof(ErrorType.Unprocessable));
        result.Errors[0].Code.ShouldBe(ErrorCatalog.UnprocessableEntity);
    }
}
