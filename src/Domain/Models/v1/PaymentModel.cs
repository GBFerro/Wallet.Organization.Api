using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class PaymentModel
{
    public Guid Id { get; set; }

    public Guid TransactionId { get; set; }

    public decimal Amount { get; set; }

    public RecurrenceType Frequency { get; set; }

    public int? Installment { get; set; }

    public string? Currency { get; set; }

    public PaymentMethodType Method { get; set; }

    public BankModel? BankInfo { get; set; }
}
