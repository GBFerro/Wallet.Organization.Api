using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class PaymentModel
{
    public Guid Id { get; private set; }

    public decimal Amount { get; private set; }

    public RecurrenceType Frequency { get; private set; }

    public int? Installment { get; private set; }

    public string Currency { get; private set; } = null!;

    public PaymentMethodType Method { get; private set; }

    public BankModel? BankInfo { get; private set; }

    private PaymentModel(
        decimal amount,
        RecurrenceType frequency,
        PaymentMethodType method,
        string currency,
        int? installment,
        BankModel? bankInfo
    )
    {
        Id = Guid.NewGuid();
        Amount = amount;
        Frequency = frequency;
        Method = method;
        Currency = currency;
        Installment = installment;
        BankInfo = bankInfo;
    }

    public static PaymentModel Create(
        decimal amount,
        RecurrenceType frequency,
        PaymentMethodType method,
        string currency,
        int? installment = null,
        BankModel? bankInfo = null
    )
    {
        if (amount <= 0)
        {
            throw new ArgumentException(
                "Amount deve ser maior que zero.",
                nameof(amount)
            );
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            throw new ArgumentException(
                "Currency deve ser um código ISO de 3 letras (ex.: BRL, USD).",
                nameof(currency)
            );
        }

        if (installment is <= 0)
        {
            throw new ArgumentException(
                "Installment, quando informado, deve ser maior que zero.",
                nameof(installment)
            );
        }

        if (installment is not null && frequency is not RecurrenceType.Monthly)
        {
            throw new Exception(ErrorCatalog.PaymentInstallmentRequiresMonthly);
        }

        if (installment is <= 1)
        {
            throw new Exception(ErrorCatalog.PaymentInstallmentInvalid);
        }

        return new PaymentModel(
            amount,
            frequency,
            method,
            currency.Trim().ToUpperInvariant(),
            installment,
            bankInfo
        );
    }

    public static PaymentModel Restore(
        Guid id,
        decimal amount,
        RecurrenceType frequency,
        PaymentMethodType method,
        string currency,
        int? installment = null,
        BankModel? bankInfo = null
    )
    {
        var payment = new PaymentModel(
            amount,
            frequency,
            method,
            currency.Trim().ToUpperInvariant(),
            installment,
            bankInfo
        )
        {
            Id = id,
        };

        return payment;
    }
}
