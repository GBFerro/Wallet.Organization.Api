using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.RequestDTO.v1.Data;

public class TransactionFilters
{
    public TransactionType Type { get; set; }

    public PaymentMethodType PaymentType { get; set; }
}
