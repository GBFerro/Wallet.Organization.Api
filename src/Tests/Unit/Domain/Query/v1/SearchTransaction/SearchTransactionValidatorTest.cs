using FluentValidation.Results;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Query.v1.SearchTransaction;

namespace Wallet.Organization.Tests.Unit.Domain.Query.v1.SearchTransaction;

public sealed class SearchTransactionValidatorTest
{
    private const TransactionType UndefinedType = (TransactionType)999;
    private const PaymentMethodType UndefinedPaymentType = (PaymentMethodType)999;

    private readonly SearchTransactionValidator _sut = new();

    private static string Codes(ValidationResult result) =>
        string.Join(", ", result.Errors.Select(e => e.ErrorCode));

    private async Task<ValidationResult> Validate(
        TransactionType type = TransactionType.None,
        PaymentMethodType paymentType = PaymentMethodType.None
    ) =>
        await _sut.ValidateAsync(
            new SearchTransactionsQuery { Type = type, PaymentType = paymentType },
            TestContext.Current.CancellationToken
        );

    [Fact]
    public async Task Validate_WhenQueryIsEmpty_ShouldPassSoAnUnfilteredSearchIsAllowed()
    {
        var result = await Validate();

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public async Task Validate_WhenTypeIsDefined_ShouldPass(TransactionType type)
    {
        var result = await Validate(type: type);

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData(PaymentMethodType.Pix)]
    [InlineData(PaymentMethodType.CreditCard)]
    [InlineData(PaymentMethodType.DebitCard)]
    public async Task Validate_WhenPaymentTypeIsDefined_ShouldPass(
        PaymentMethodType paymentType
    )
    {
        var result = await Validate(paymentType: paymentType);

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Fact]
    public async Task Validate_WhenTypeIsNotADefinedEnumValue_ShouldFailAsInvalidType()
    {
        var result = await Validate(type: UndefinedType);

        result.IsValid.ShouldBeFalse();
        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldContain(ErrorCatalog.TransactionTypeInvalid, Codes(result));
    }

    [Fact]
    public async Task Validate_WhenPaymentTypeIsNotADefinedEnumValue_ShouldFailAsInvalidMethod()
    {
        var result = await Validate(paymentType: UndefinedPaymentType);

        result.IsValid.ShouldBeFalse();
        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldContain(ErrorCatalog.PaymentMethodInvalid, Codes(result));
    }
}
