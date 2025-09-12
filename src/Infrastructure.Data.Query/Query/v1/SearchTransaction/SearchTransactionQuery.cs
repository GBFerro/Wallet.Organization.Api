using MediatR;

namespace Wallet.Organization.Infrastructure.Data.Query.Query.v1.SearchTransaction;

public class SearchTransactionQuery : IRequest<IEnumerable<SearchTransactionResponse>>
{
}
