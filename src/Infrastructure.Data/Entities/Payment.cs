using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Infrastructure.Data.Entities;

public sealed class Payment
{
    public Guid Id { get; set; }
    public Guid TransactionId { get; set; }
    public decimal Amount { get; set; }
    public RecurrenceType Frequency { get; set; }
    public int? Installment { get; set; }
    public string Currency { get; set; } = null!;
    public PaymentMethodType Method { get; set; }

    public Transaction? Transaction { get; set; }
    public Bank? BankInfo { get; set; }
}
