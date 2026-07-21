using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionsHandler(ITransactionDataSource transactionDataSource)
    : IResultHandler<SearchTransactionsQuery, IEnumerable<SearchTransactionsResponse>>
{
    public async Task<Result<IEnumerable<SearchTransactionsResponse>>> Handle(
        SearchTransactionsQuery request,
        CancellationToken cancellationToken
    )
    {
        var warnings = new List<Warning>();
        IEnumerable<Transaction> transactionsResult;

        transactionsResult = await transactionDataSource.SearchTransactionsAsync(
            new() { PaymentType = request.PaymentType, Type = request.Type }
        );

        if (transactionsResult is null || !transactionsResult.Any())
        {
            warnings.Add(
                Warning.Custom("Transactions.Empty", ErrorCatalog.TransactionsEmpty)
            );
        }

        return Result<IEnumerable<SearchTransactionsResponse>>.Success(
            transactionsResult.Select(transaction =>
                SearchTransactionsResponse.FromEntity(transaction)
            ),
            warnings
        );
    }
}
