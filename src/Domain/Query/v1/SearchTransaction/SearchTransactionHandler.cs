using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public class SearchTransactionHandler : IRequestHandler<SearchTransactionQuery, IEnumerable<SearchTransactionResponse>>
{
    private readonly ITransactionDataSource _postgresDataSource;
    private readonly INotificationContext _notificationContext;

    public SearchTransactionHandler(
        ITransactionDataSource postgresDataSource,
        INotificationContext notificationContext
    )
    {
        _postgresDataSource = postgresDataSource;
        _notificationContext = notificationContext;
    }

    public async Task<IEnumerable<SearchTransactionResponse>> Handle(SearchTransactionQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _postgresDataSource.SearchTransactions();

        if (transactions is null || !transactions.Any())
        {
            _notificationContext.AddError(Error.NotFound(ErrorCatalog.TransactionNotFound));
            return [];
        }

        return transactions.Select(t => (SearchTransactionResponse)t);
    }
}
