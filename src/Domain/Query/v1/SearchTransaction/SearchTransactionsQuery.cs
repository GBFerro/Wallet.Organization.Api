using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionsQuery : IResultRequest<IEnumerable<SearchTransactionsResponse>>
{
}
