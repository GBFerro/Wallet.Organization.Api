using System.ComponentModel.DataAnnotations;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Entities.v1;

public sealed class Payment
{
    [Key]
    public Guid Id { get; set; }

    public Guid TransactionId { get; set; }

    public decimal Amount { get; set; }

    public RecurrenceType Frequency { get; set; }

    public int? Installment { get; set; }

    public string Currency { get; set; }

    public PaymentMethodType Method { get; set; }

    public Bank? BankInfo { get; set; }

    public Transaction Transaction { get; set; }
}
