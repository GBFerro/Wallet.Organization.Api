using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionsQuery
    : IResultRequest<IEnumerable<SearchTransactionsResponse>>
{
    public TransactionEnum Type { get; set; } = TransactionEnum.None;

    public PaymentMethodEnum PaymentType { get; set; } = PaymentMethodEnum.None;
}
