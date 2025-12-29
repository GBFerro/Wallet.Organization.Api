using MediatR;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Infrastructure.Data.Query.Query.v1.SearchTransaction;

public class SearchTransactionHandler : IRequestHandler<SearchTransactionQuery, IEnumerable<SearchTransactionResponse>>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public SearchTransactionHandler(
        ITransactionDataSource postgresDataSource
    )
    {
        _postgresDataSource = postgresDataSource;
    }

    public async Task<IEnumerable<SearchTransactionResponse>> Handle(SearchTransactionQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _postgresDataSource.SearchTransactions();

        var teste = transactions.Select(t => (SearchTransactionResponse)t);

        return transactions.Select(t => (SearchTransactionResponse)t);
    }
}
