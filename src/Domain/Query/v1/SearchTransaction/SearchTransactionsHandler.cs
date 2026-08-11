using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.RequestDTO.v1.Data;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionsHandler(ITransactionDataSource transactionDataSource)
    : IResultHandler<SearchTransactionsQuery, IEnumerable<SearchTransactionsResponse>>
{
    public async Task<Result<IEnumerable<SearchTransactionsResponse>>> Handle(
        SearchTransactionsQuery request,
        CancellationToken cancellationToken
    )
    {
        var transactions = await transactionDataSource.SearchTransactionsAsync(
            new TransactionFilters
            {
                Type = request.Type,
                PaymentType = request.PaymentType,
            },
            cancellationToken
        );

        var responses = transactions
            .Select(SearchTransactionsResponse.FromModel)
            .ToList();

        List<Warning> warnings =
            responses.Count == 0
                ? [Warning.Custom("Transactions.Empty", ErrorCatalog.TransactionsEmpty)]
                : [];

        return Result<IEnumerable<SearchTransactionsResponse>>.Success(
            responses,
            warnings
        );
    }
}
