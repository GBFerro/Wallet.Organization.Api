using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.RequestDTO.v1.Data;

public class TransactionFilters
{
    public TransactionEnum Type { get; set; }

    public PaymentMethodEnum PaymentType { get; set; }
}
