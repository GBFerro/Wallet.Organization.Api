using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public sealed class UpdateTransactionValidator
    : AbstractValidator<UpdateTransactionCommand>
{
    public UpdateTransactionValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithErrorCode(ErrorCatalog.TransactionIdRequired);

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.TransactionDescriptionRequired)
            .MaximumLength(250)
            .WithErrorCode(ErrorCatalog.TransactionDescriptionTooLong);

        RuleFor(x => x.Date)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.TransactionDateRequired);

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithErrorCode(ErrorCatalog.TransactionTypeInvalid);

        RuleFor(x => x.Payment).NotNull().WithErrorCode(ErrorCatalog.PaymentRequired);

        When(x => x.Payment is not null, ValidatePayment());
    }

    private Action ValidatePayment()
    {
        return () =>
        {
            RuleFor(x => x.Payment.Amount)
                .GreaterThan(0)
                .WithErrorCode(ErrorCatalog.PaymentAmountInvalid);

            RuleFor(x => x.Payment.Currency)
                .NotEmpty()
                .Length(3)
                .WithErrorCode(ErrorCatalog.PaymentCurrencyInvalid);

            RuleFor(x => x.Payment.Method)
                .IsInEnum()
                .WithErrorCode(ErrorCatalog.PaymentMethodInvalid);

            RuleFor(x => x.Payment.Frequency)
                .IsInEnum()
                .WithErrorCode(ErrorCatalog.PaymentFrequencyInvalid);

            RuleFor(x => x.Payment.Installment)
                .GreaterThan(1)
                .When(x => x.Payment.Installment.HasValue)
                .WithErrorCode(ErrorCatalog.PaymentInstallmentInvalid);

            RuleFor(x => x.Payment.Installment)
                .Null()
                .When(x => x.Payment.Frequency is not RecurrenceType.Monthly)
                .WithErrorCode(ErrorCatalog.PaymentInstallmentRequiresMonthly);

            When(x => x.Payment?.BankInfo is not null, ValidateBankInfo());
        };
    }

    private Action ValidateBankInfo()
    {
        return () =>
        {
            RuleFor(x => x.Payment!.BankInfo!.Name)
                .NotEmpty()
                .WithErrorCode(ErrorCatalog.BankNameRequired)
                .MaximumLength(200)
                .WithErrorCode(ErrorCatalog.BankNameTooLong);

            RuleFor(x => x.Payment!.BankInfo!.Card)
                .IsInEnum()
                .WithErrorCode(ErrorCatalog.BankCardInvalid);
        };
    }
}
