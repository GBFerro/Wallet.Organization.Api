using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionsHandler
    : IResultHandler<SearchTransactionsQuery, IEnumerable<SearchTransactionsResponse>>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public SearchTransactionsHandler(ITransactionDataSource postgresDataSource)
    {
        _postgresDataSource = postgresDataSource;
    }

    public async Task<Result<IEnumerable<SearchTransactionsResponse>>> Handle(
        SearchTransactionsQuery request,
        CancellationToken cancellationToken
    )
    {
        var warnings = new List<Warning>();
        IEnumerable<Transaction> transactionsResult;

        transactionsResult = await _postgresDataSource.SearchTransactionsAsync(
            new() { PaymentType = request.PaymentType, Type = request.Type }
        );

        if (transactionsResult is null || !transactionsResult.Any())
        {
            warnings.Add(
                Warning.Custom("Transactions.Empty", ErrorCatalog.TransactionsEmpty)
            );
        }

        return Result<IEnumerable<SearchTransactionsResponse>>.Success(
            transactionsResult.Select(t => (SearchTransactionsResponse)t),
            warnings
        );
    }
}
