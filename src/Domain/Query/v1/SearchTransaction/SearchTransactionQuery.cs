using MediatR;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionQuery : IRequest<IEnumerable<SearchTransactionResponse>>
{
}
