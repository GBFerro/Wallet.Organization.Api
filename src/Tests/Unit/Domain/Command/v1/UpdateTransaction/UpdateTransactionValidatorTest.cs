using FluentValidation.Results;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.UpdateTransaction;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.UpdateTransaction;

public sealed class UpdateTransactionValidatorTest
{
    private readonly UpdateTransactionValidator _sut = new();

    private static UpdateTransactionCommand With(
        Guid? id = null,
        string description = "aluguel",
        decimal amount = 100m,
        string currency = "BRL",
        RecurrenceType frequency = RecurrenceType.OneTime,
        int? installment = null,
        string bankName = "Banco Novo"
    ) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            Type = TransactionType.Expense,
            Description = description,
            Date = new DateOnly(2026, 2, 15),
            Payment = new UpdateTransactionCommand.PaymentCommand
            {
                Amount = amount,
                Currency = currency,
                Frequency = frequency,
                Installment = installment,
                Method = PaymentMethodType.CreditCard,
                BankInfo = new UpdateTransactionCommand.BankCommand
                {
                    Name = bankName,
                    Card = CardType.Virtual,
                },
            },
        };

    private static string Codes(ValidationResult result) =>
        string.Join(", ", result.Errors.Select(e => e.ErrorCode));

    private static void ShouldFailWith(ValidationResult result, string expectedCode)
    {
        result.IsValid.ShouldBeFalse();
        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldContain(expectedCode, $"errors were: {Codes(result)}");
    }

    [Fact]
    public void Validate_WhenCommandIsWellFormed_ShouldPass()
    {
        var result = _sut.Validate(With());

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFailAsRequired()
    {
        var result = _sut.Validate(With(id: Guid.Empty));

        ShouldFailWith(result, ErrorCatalog.TransactionIdRequired);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenDescriptionIsBlank_ShouldFailAsRequired(string description)
    {
        var result = _sut.Validate(With(description: description));

        ShouldFailWith(result, ErrorCatalog.TransactionDescriptionRequired);
    }

    [Fact]
    public void Validate_WhenDescriptionExceedsTheLimit_ShouldFailAsTooLong()
    {
        var result = _sut.Validate(With(description: new string('a', 251)));

        ShouldFailWith(result, ErrorCatalog.TransactionDescriptionTooLong);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenAmountIsNotPositive_ShouldFail(decimal amount)
    {
        var result = _sut.Validate(With(amount: amount));

        ShouldFailWith(result, ErrorCatalog.PaymentAmountInvalid);
    }

    [Theory]
    [InlineData("BR")]
    [InlineData("BRLL")]
    [InlineData("")]
    public void Validate_WhenCurrencyIsNotThreeLetters_ShouldFail(string currency)
    {
        var result = _sut.Validate(With(currency: currency));

        ShouldFailWith(result, ErrorCatalog.PaymentCurrencyInvalid);
    }

    [Fact]
    public void Validate_WhenInstallmentIsSetOnANonMonthlyPayment_ShouldFail()
    {
        var result = _sut.Validate(
            With(frequency: RecurrenceType.OneTime, installment: 3)
        );

        ShouldFailWith(result, ErrorCatalog.PaymentInstallmentRequiresMonthly);
    }

    [Fact]
    public void Validate_WhenInstallmentIsOne_ShouldFail()
    {
        var result = _sut.Validate(
            With(frequency: RecurrenceType.Monthly, installment: 1)
        );

        ShouldFailWith(result, ErrorCatalog.PaymentInstallmentInvalid);
    }

    [Fact]
    public void Validate_WhenMonthlyPaymentIsInstalled_ShouldPass()
    {
        var result = _sut.Validate(
            With(frequency: RecurrenceType.Monthly, installment: 3)
        );

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenBankNameIsBlank_ShouldFailAsRequired(string bankName)
    {
        var result = _sut.Validate(With(bankName: bankName));

        ShouldFailWith(result, ErrorCatalog.BankNameRequired);
    }
}
