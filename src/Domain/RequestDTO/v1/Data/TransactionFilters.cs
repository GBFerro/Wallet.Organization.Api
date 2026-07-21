using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.RequestDTO.v1.Data;

public class TransactionFilters
{
    public TransactionType Type { get; set; }

    public PaymentMethodType PaymentType { get; set; }
}
