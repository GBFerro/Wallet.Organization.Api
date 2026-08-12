using NSubstitute;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Query.v1.SearchTransaction;
using Wallet.Organization.Domain.RequestDTO.v1.Data;

namespace Wallet.Organization.Tests.Unit.Domain.Query.v1.SearchTransaction;

public sealed class SearchTransactionsHandlerTest
{
    private static readonly Guid UserId = Guid.Parse(
        "11111111-1111-1111-1111-111111111111"
    );
    private static readonly DateOnly TransactionDate = new(2026, 3, 4);

    private readonly ITransactionDataSource _dataSource =
        Substitute.For<ITransactionDataSource>();
    private readonly SearchTransactionsHandler _sut;

    public SearchTransactionsHandlerTest() =>
        _sut = new SearchTransactionsHandler(_dataSource);

    private static BankModel Bank() =>
        BankModel.Restore(Guid.NewGuid(), "Nubank", CardType.Virtual);

    private static PaymentModel Payment(BankModel? bankInfo = null) =>
        PaymentModel.Restore(
            Guid.NewGuid(),
            149.90m,
            RecurrenceType.Monthly,
            PaymentMethodType.CreditCard,
            "BRL",
            installment: 3,
            bankInfo: bankInfo
        );

    private static TransactionModel Transaction(PaymentModel? payment) =>
        TransactionModel.Restore(
            Guid.NewGuid(),
            TransactionType.Expense,
            UserId,
            "groceries",
            TransactionDate,
            payment
        );

    private void DataSourceReturns(params TransactionModel[] transactions) =>
        _dataSource
            .SearchTransactionsAsync(
                Arg.Any<TransactionFilters>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(transactions);

    private Task<Result<IEnumerable<SearchTransactionsResponse>>> HandleAsync(
        SearchTransactionsQuery? query = null
    ) =>
        _sut.Handle(
            query ?? new SearchTransactionsQuery(),
            TestContext.Current.CancellationToken
        );

    [Fact]
    public async Task Handle_ShouldMapEveryTransactionReturnedByTheDataSource()
    {
        DataSourceReturns(Transaction(Payment()), Transaction(Payment()));

        var result = await HandleAsync();

        result.IsSuccess.ShouldBeTrue();
        result.Data.Count().ShouldBe(2);
    }

    [Fact]
    public async Task Handle_ShouldForwardTheQueryFiltersToTheDataSource()
    {
        TransactionFilters? captured = null;
        _dataSource
            .SearchTransactionsAsync(
                Arg.Do<TransactionFilters>(filters => captured = filters),
                Arg.Any<CancellationToken>()
            )
            .Returns([]);

        await HandleAsync(
            new SearchTransactionsQuery
            {
                Type = TransactionType.Income,
                PaymentType = PaymentMethodType.Pix,
            }
        );

        captured.ShouldNotBeNull();
        captured.Type.ShouldBe(TransactionType.Income);
        captured.PaymentType.ShouldBe(PaymentMethodType.Pix);
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationTokenToDataSource()
    {
        using var cts = new CancellationTokenSource();
        DataSourceReturns();

        await _sut.Handle(new SearchTransactionsQuery(), cts.Token);

        await _dataSource
            .Received(1)
            .SearchTransactionsAsync(Arg.Any<TransactionFilters>(), cts.Token);
    }

    [Fact]
    public async Task Handle_WhenNothingMatches_ShouldReturnSuccessWithTheEmptyWarning()
    {
        DataSourceReturns();

        var result = await HandleAsync();

        result.IsSuccess.ShouldBeTrue();
        result.Data.ShouldBeEmpty();
        result.Errors.ShouldBeEmpty();
        result.Warnings.ShouldHaveSingleItem();
        result.Warnings[0].Message.ShouldBe(ErrorCatalog.TransactionsEmpty);
    }

    [Fact]
    public async Task Handle_WhenTransactionsMatch_ShouldNotWarn()
    {
        DataSourceReturns(Transaction(Payment()));

        var result = await HandleAsync();

        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldMapThePaymentDetails()
    {
        var bank = Bank();
        DataSourceReturns(Transaction(Payment(bank)));

        var result = await HandleAsync();

        var payment = result.Data.ShouldHaveSingleItem().Payment.ShouldNotBeNull();
        payment.Amount.ShouldBe(149.90m);
        payment.Currency.ShouldBe("BRL");
        payment.Frequency.ShouldBe(RecurrenceType.Monthly);
        payment.Installment.ShouldBe(3);
        payment.Method.ShouldBe(PaymentMethodType.CreditCard);
        payment.BankInfo.ShouldNotBeNull().Name.ShouldBe(bank.Name);
    }

    [Fact]
    public async Task Handle_ShouldMapTheTransactionDetails()
    {
        var transaction = Transaction(Payment());
        DataSourceReturns(transaction);

        var result = await HandleAsync();

        var response = result.Data.ShouldHaveSingleItem();
        response.Id.ShouldBe(transaction.Id);
        response.Description.ShouldBe("groceries");
        response.Date.ShouldBe(TransactionDate);
        response.Type.ShouldBe(TransactionType.Expense);
    }

    [Fact]
    public async Task Handle_WhenTransactionHasNoPayment_ShouldMapPaymentAsNull()
    {
        DataSourceReturns(Transaction(payment: null));

        var result = await HandleAsync();

        result.Data.ShouldHaveSingleItem().Payment.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenPaymentHasNoBankInfo_ShouldMapBankInfoAsNull()
    {
        DataSourceReturns(Transaction(Payment(bankInfo: null)));

        var result = await HandleAsync();

        result
            .Data.ShouldHaveSingleItem()
            .Payment.ShouldNotBeNull()
            .BankInfo.ShouldBeNull();
    }
}
