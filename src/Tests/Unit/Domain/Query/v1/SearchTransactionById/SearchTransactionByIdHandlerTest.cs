using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Query.v1.SearchTransactionById;

namespace Wallet.Organization.Tests.Unit.Domain.Query.v1.SearchTransactionById;

public sealed class SearchTransactionByIdHandlerTest
{
    private static readonly Guid UserId = Guid.Parse(
        "11111111-1111-1111-1111-111111111111"
    );
    private static readonly DateOnly TransactionDate = new(2026, 3, 4);

    private readonly ITransactionDataSource _dataSource =
        Substitute.For<ITransactionDataSource>();
    private readonly SearchTransactionByIdHandler _sut;

    public SearchTransactionByIdHandlerTest() =>
        _sut = new SearchTransactionByIdHandler(_dataSource);

    private static PaymentModel Payment(BankModel? bankInfo = null) =>
        PaymentModel.Restore(
            Guid.NewGuid(),
            80m,
            RecurrenceType.OneTime,
            PaymentMethodType.Pix,
            "BRL",
            installment: null,
            bankInfo: bankInfo
        );

    private static TransactionModel Transaction(Guid id, PaymentModel? payment) =>
        TransactionModel.Restore(
            id,
            TransactionType.Income,
            UserId,
            "salary",
            TransactionDate,
            payment
        );

    private void DataSourceReturns(TransactionModel? transaction) =>
        _dataSource
            .SearchTransactionByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(transaction);

    private Task<Result<SearchTransactionByIdResponse>> HandleAsync(Guid id) =>
        _sut.Handle(
            new SearchTransactionByIdQuery(id),
            TestContext.Current.CancellationToken
        );

    [Fact]
    public async Task Handle_WhenTransactionExists_ShouldReturnSuccessWithTheMappedResponse()
    {
        var id = Guid.NewGuid();
        DataSourceReturns(Transaction(id, Payment()));

        var result = await HandleAsync(id);

        result.IsSuccess.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
        result.Data.Id.ShouldBe(id);
        result.Data.Description.ShouldBe("salary");
        result.Data.Date.ShouldBe(TransactionDate);
        result.Data.Type.ShouldBe(TransactionType.Income);
    }

    [Fact]
    public async Task Handle_WhenTransactionDoesNotExist_ShouldReturnNotFoundFailure()
    {
        DataSourceReturns(transaction: null);

        var result = await HandleAsync(Guid.NewGuid());

        result.IsSuccess.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].Code.ShouldBe(nameof(ErrorType.NotFound));
        result.Errors[0].Message.ShouldBe(ErrorCatalog.TransactionNotFound);
    }

    [Fact]
    public async Task Handle_ShouldPassTheRequestedIdToTheDataSource()
    {
        var id = Guid.NewGuid();
        DataSourceReturns(Transaction(id, Payment()));

        await HandleAsync(id);

        await _dataSource
            .Received(1)
            .SearchTransactionByIdAsync(id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationTokenToDataSource()
    {
        using var cts = new CancellationTokenSource();
        var id = Guid.NewGuid();
        DataSourceReturns(Transaction(id, Payment()));

        await _sut.Handle(new SearchTransactionByIdQuery(id), cts.Token);

        await _dataSource.Received(1).SearchTransactionByIdAsync(id, cts.Token);
    }

    [Fact]
    public async Task Handle_ShouldMapThePaymentDetails()
    {
        var id = Guid.NewGuid();
        var bank = BankModel.Restore(Guid.NewGuid(), "Itau", CardType.Physical);
        DataSourceReturns(Transaction(id, Payment(bank)));

        var result = await HandleAsync(id);

        var payment = result.Data.Payment.ShouldNotBeNull();
        payment.Amount.ShouldBe(80m);
        payment.Currency.ShouldBe("BRL");
        payment.Frequency.ShouldBe(RecurrenceType.OneTime);
        payment.Installment.ShouldBeNull();
        payment.Method.ShouldBe(PaymentMethodType.Pix);
        payment.BankInfo.ShouldNotBeNull().Card.ShouldBe(CardType.Physical);
    }

    [Fact]
    public async Task Handle_WhenTransactionHasNoPayment_ShouldMapPaymentAsNull()
    {
        var id = Guid.NewGuid();
        DataSourceReturns(Transaction(id, payment: null));

        var result = await HandleAsync(id);

        result.IsSuccess.ShouldBeTrue();
        result.Data.Payment.ShouldBeNull();
    }
}
