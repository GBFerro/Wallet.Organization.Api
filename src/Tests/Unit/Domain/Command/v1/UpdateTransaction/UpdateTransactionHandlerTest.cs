using NSubstitute;
using NSubstitute.ReturnsExtensions;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.UpdateTransaction;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.UpdateTransaction;

public sealed class UpdateTransactionHandlerTest
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid TransactionId = Guid.NewGuid();
    private static readonly Guid PaymentId = Guid.NewGuid();
    private static readonly Guid BankId = Guid.NewGuid();

    private readonly ITransactionDataSource _dataSource =
        Substitute.For<ITransactionDataSource>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly UpdateTransactionHandler _sut;

    private TransactionModel? _submitted;

    public UpdateTransactionHandlerTest()
    {
        _userContext.IsAuthenticated.Returns(returnThis: true);
        _userContext.UserId.Returns(UserId);

        _sut = new UpdateTransactionHandler(_dataSource, _userContext);
    }

    private static TransactionModel Stored(bool withBankInfo = true) =>
        TransactionModel.Restore(
            id: TransactionId,
            type: TransactionType.Expense,
            userId: UserId,
            description: "aluguel",
            date: new DateOnly(2026, 1, 10),
            payment: PaymentModel.Restore(
                id: PaymentId,
                amount: 100m,
                frequency: RecurrenceType.OneTime,
                method: PaymentMethodType.Pix,
                currency: "BRL",
                installment: null,
                bankInfo: withBankInfo
                    ? BankModel.Restore(BankId, "Banco Velho", CardType.Physical)
                    : null
            )
        );

    private static UpdateTransactionCommand Command(
        string description = "aluguel reajustado",
        decimal amount = 250m,
        UpdateTransactionCommand.BankCommand? bankInfo = null
    ) =>
        new()
        {
            Id = TransactionId,
            Type = TransactionType.Expense,
            Description = description,
            Date = new DateOnly(2026, 2, 15),
            Payment = new UpdateTransactionCommand.PaymentCommand
            {
                Amount = amount,
                Currency = "BRL",
                Frequency = RecurrenceType.OneTime,
                Method = PaymentMethodType.CreditCard,
                BankInfo =
                    bankInfo
                    ?? new UpdateTransactionCommand.BankCommand
                    {
                        Name = "Banco Novo",
                        Card = CardType.Virtual,
                    },
            },
        };

    private void StoredTransactionIs(TransactionModel? transaction) =>
        _dataSource
            .SearchTransactionByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(transaction);

    private void CaptureSubmitted() =>
        _dataSource
            .UpdateTransactionAsync(
                Arg.Do<TransactionModel>(model => _submitted = model),
                Arg.Any<CancellationToken>()
            )
            .Returns(call => call.Arg<TransactionModel>()!);

    private Task<Result<UpdateTransactionResponse>> HandleAsync(
        UpdateTransactionCommand? command = null
    ) => _sut.Handle(command ?? Command(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Handle_WhenTransactionExists_ShouldReturnTheUpdatedTransaction()
    {
        StoredTransactionIs(Stored());
        CaptureSubmitted();

        var result = await HandleAsync();

        result.IsSuccess.ShouldBeTrue();
        result.Data.Id.ShouldBe(TransactionId);
        result.Data.Description.ShouldBe("aluguel reajustado");
        result.Data.Date.ShouldBe(new DateOnly(2026, 2, 15));
        result.Data.Payment.ShouldNotBeNull();
        result.Data.Payment.Amount.ShouldBe(250m);
        result.Data.Payment.Method.ShouldBe(PaymentMethodType.CreditCard);
    }

    [Fact]
    public async Task Handle_ShouldKeepTheTransactionPaymentAndBankIdentifiers()
    {
        StoredTransactionIs(Stored());
        CaptureSubmitted();

        var result = await HandleAsync();

        result.Data.Id.ShouldBe(TransactionId);
        result.Data.Payment!.Id.ShouldBe(PaymentId);
        result.Data.Payment.BankInfo!.Id.ShouldBe(BankId);
    }

    [Fact]
    public async Task Handle_ShouldSubmitTheEditedTransactionToThePort()
    {
        StoredTransactionIs(Stored());
        CaptureSubmitted();

        await HandleAsync();

        _submitted.ShouldNotBeNull();
        _submitted.Id.ShouldBe(TransactionId);
        _submitted.Description.ShouldBe("aluguel reajustado");
        _submitted.Payment!.Amount.ShouldBe(250m);
        _submitted.Payment.BankInfo!.Name.ShouldBe("Banco Novo");
    }

    [Fact]
    public async Task Handle_WhenBankInfoIsOmitted_ShouldClearIt()
    {
        StoredTransactionIs(Stored());
        CaptureSubmitted();

        var command = Command();
        var result = await HandleAsync(
            command with
            {
                Payment = new UpdateTransactionCommand.PaymentCommand
                {
                    Amount = command.Payment.Amount,
                    Currency = command.Payment.Currency,
                    Frequency = command.Payment.Frequency,
                    Method = command.Payment.Method,
                    BankInfo = null,
                },
            }
        );

        result.Data.Payment!.BankInfo.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenStoredTransactionHasNoBankInfo_ShouldAttachTheNewOne()
    {
        StoredTransactionIs(Stored(withBankInfo: false));
        CaptureSubmitted();

        var result = await HandleAsync();

        result.Data.Payment!.BankInfo.ShouldNotBeNull();
        result.Data.Payment.BankInfo.Name.ShouldBe("Banco Novo");
    }

    [Fact]
    public async Task Handle_WhenTransactionDoesNotExist_ShouldReturnNotFound()
    {
        StoredTransactionIs(null);

        var result = await HandleAsync();

        result.IsSuccess.ShouldBeFalse();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.NotFound));
        result.Errors[0].Message.ShouldBe(ErrorCatalog.TransactionNotFound);
    }

    [Fact]
    public async Task Handle_WhenTransactionDoesNotExist_ShouldNotAttemptTheUpdate()
    {
        StoredTransactionIs(null);

        await HandleAsync();

        await _dataSource
            .DidNotReceiveWithAnyArgs()
            .UpdateTransactionAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_WhenTheRowVanishesBeforeTheWrite_ShouldReturnNotFound()
    {
        StoredTransactionIs(Stored());
        _dataSource
            .UpdateTransactionAsync(
                Arg.Any<TransactionModel>(),
                Arg.Any<CancellationToken>()
            )
            .ReturnsNull();

        var result = await HandleAsync();

        result.IsSuccess.ShouldBeFalse();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.NotFound));
    }

    [Fact]
    public async Task Handle_WhenUserIsNotAuthenticated_ShouldReturnUnauthorized()
    {
        _userContext.IsAuthenticated.Returns(returnThis: false);

        var result = await HandleAsync();

        result.IsSuccess.ShouldBeFalse();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.Unauthorized));

        await _dataSource
            .DidNotReceiveWithAnyArgs()
            .SearchTransactionByIdAsync(default, TestContext.Current.CancellationToken);
    }
}
