using System.Globalization;
using FluentValidation.Results;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.CreateTransaction;

public sealed class CreateTransactionValidatorTest
{
    private readonly CreateTransactionValidator _sut = new();

    private static CreateTransactionCommand With(
        string? description = null,
        DateOnly? date = null,
        TransactionType? type = null,
        decimal? amount = null,
        string? currency = null,
        PaymentMethodType? method = null,
        RecurrenceType? frequency = null,
        int? installment = null,
        bool bankInfo = true,
        string? bankName = null,
        CardType? card = null
    )
    {
        var valid = TransactionFakers.Command().Generate();

        return new CreateTransactionCommand
        {
            Type = type ?? valid.Type,
            Description = description ?? valid.Description,
            Date = date ?? valid.Date,
            Payment = new CreateTransactionCommand.PaymentCommand
            {
                Amount = amount ?? valid.Payment.Amount,
                Currency = currency ?? valid.Payment.Currency,
                Frequency = frequency ?? valid.Payment.Frequency,
                Installment = installment,
                Method = method ?? valid.Payment.Method,
                BankInfo = bankInfo
                    ? new CreateTransactionCommand.BankCommand
                    {
                        Name = bankName ?? valid.Payment.BankInfo!.Name,
                        Card = card ?? valid.Payment.BankInfo!.Card,
                    }
                    : null,
            },
        };
    }

    private static void ShouldFailWith(ValidationResult result, string expectedCode)
    {
        result.IsValid.ShouldBeFalse();
        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldContain(expectedCode, $"errors were: {Codes(result)}");
    }

    private static string Codes(ValidationResult result) =>
        string.Join(", ", result.Errors.Select(e => e.ErrorCode));

    [Fact]
    public void Validate_WhenCommandIsWellFormed_ShouldPass()
    {
        var result = _sut.Validate(With());

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Fact]
    public void Validate_WhenCommandHasNoBankInfo_ShouldPass()
    {
        var result = _sut.Validate(With(bankInfo: false));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenDescriptionIsBlank_ShouldFail(string description)
    {
        ShouldFailWith(
            _sut.Validate(With(description: description)),
            ErrorCatalog.TransactionDescriptionRequired
        );
    }

    [Fact]
    public void Validate_WhenDescriptionExceeds250Characters_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(description: new string('a', 251))),
            ErrorCatalog.TransactionDescriptionTooLong
        );
    }

    [Fact]
    public void Validate_WhenDescriptionIsExactly250Characters_ShouldPass()
    {
        var result = _sut.Validate(With(description: new string('a', 250)));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Fact]
    public void Validate_WhenDateIsDefault_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(date: default(DateOnly))),
            ErrorCatalog.TransactionDateRequired
        );
    }

    [Fact]
    public void Validate_WhenTypeIsNotAValidEnumMember_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(type: (TransactionType)99)),
            ErrorCatalog.TransactionTypeInvalid
        );
    }

    [Theory]
    [InlineData(TransactionType.None)]
    [InlineData(PaymentMethodType.None)]
    [InlineData(RecurrenceType.None)]
    [InlineData(CardType.None)]
    public void Validate_WhenValueIsTheNoneSentinel_ShouldPass(object sentinel)
    {
        var command = sentinel switch
        {
            TransactionType type => With(type: type),
            PaymentMethodType method => With(method: method),
            RecurrenceType frequency => With(frequency: frequency),
            CardType card => With(card: card),
            _ => throw new ArgumentOutOfRangeException(nameof(sentinel)),
        };

        var result = _sut.Validate(command);

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1234.56)]
    public void Validate_WhenAmountIsNotPositive_ShouldFail(decimal amount)
    {
        ShouldFailWith(
            _sut.Validate(With(amount: amount)),
            ErrorCatalog.PaymentAmountInvalid
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("BR")]
    [InlineData("BRLL")]
    public void Validate_WhenCurrencyIsNotThreeLetters_ShouldFail(string currency)
    {
        ShouldFailWith(
            _sut.Validate(With(currency: currency)),
            ErrorCatalog.PaymentCurrencyInvalid
        );
    }

    [Fact]
    public void Validate_WhenMethodIsNotAValidEnumMember_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(method: (PaymentMethodType)99)),
            ErrorCatalog.PaymentMethodInvalid
        );
    }

    [Fact]
    public void Validate_WhenFrequencyIsNotAValidEnumMember_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(frequency: (RecurrenceType)99)),
            ErrorCatalog.PaymentFrequencyInvalid
        );
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(0)]
    [InlineData(1)]
    public void Validate_WhenInstallmentIsNotMoreThanOne_ShouldFail(int installment)
    {
        ShouldFailWith(
            _sut.Validate(
                With(frequency: RecurrenceType.Monthly, installment: installment)
            ),
            ErrorCatalog.PaymentInstallmentInvalid
        );
    }

    [Theory]
    [InlineData(RecurrenceType.OneTime)]
    [InlineData(RecurrenceType.Daily)]
    [InlineData(RecurrenceType.Weekly)]
    [InlineData(RecurrenceType.Yearly)]
    public void Validate_WhenInstallmentIsSetOnNonMonthlyFrequency_ShouldFail(
        RecurrenceType frequency
    )
    {
        ShouldFailWith(
            _sut.Validate(With(frequency: frequency, installment: 6)),
            ErrorCatalog.PaymentInstallmentRequiresMonthly
        );
    }

    [Fact]
    public void Validate_WhenInstallmentIsSetOnMonthlyFrequency_ShouldPass()
    {
        var result = _sut.Validate(
            With(frequency: RecurrenceType.Monthly, installment: 6)
        );

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData(RecurrenceType.OneTime)]
    [InlineData(RecurrenceType.Monthly)]
    [InlineData(RecurrenceType.Yearly)]
    public void Validate_WhenInstallmentIsAbsent_ShouldPass(RecurrenceType frequency)
    {
        var result = _sut.Validate(With(frequency: frequency, installment: null));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Fact]
    public void Validate_ShouldRejectEverythingPaymentModelCreateRejects()
    {
        foreach (var (frequency, installment) in InvalidInstallmentCombinations())
        {
            _sut.Validate(With(frequency: frequency, installment: installment))
                .IsValid.ShouldBeFalse(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"frequency={frequency}, installment={installment}"
                    )
                );

            Should.Throw<ArgumentException>(() =>
                PaymentModel.Create(
                    amount: 10m,
                    frequency: frequency,
                    method: PaymentMethodType.Pix,
                    currency: "BRL",
                    installment: installment
                )
            );
        }
    }

    private static IEnumerable<(RecurrenceType, int?)> InvalidInstallmentCombinations()
    {
        foreach (
            var frequency in new[]
            {
                RecurrenceType.OneTime,
                RecurrenceType.Daily,
                RecurrenceType.Weekly,
                RecurrenceType.Yearly,
            }
        )
        {
            yield return (frequency, 6);
        }

        yield return (RecurrenceType.Monthly, 1);
        yield return (RecurrenceType.Monthly, 0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenBankNameIsBlank_ShouldFail(string name)
    {
        ShouldFailWith(
            _sut.Validate(With(bankName: name)),
            ErrorCatalog.BankNameRequired
        );
    }

    [Fact]
    public void Validate_WhenBankNameExceeds200Characters_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(bankName: new string('b', 201))),
            ErrorCatalog.BankNameTooLong
        );
    }

    [Fact]
    public void Validate_WhenCardIsNotAValidEnumMember_ShouldFail()
    {
        ShouldFailWith(
            _sut.Validate(With(card: (CardType)99)),
            ErrorCatalog.BankCardInvalid
        );
    }

    [Fact]
    public void Validate_WhenBankInfoIsAbsent_ShouldNotEvaluateBankRules()
    {
        var result = _sut.Validate(With(bankInfo: false, bankName: null));

        result.IsValid.ShouldBeTrue(Codes(result));
    }
}
