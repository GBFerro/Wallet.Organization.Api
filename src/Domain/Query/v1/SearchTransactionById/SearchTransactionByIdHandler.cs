using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public class SearchTransactionByIdHandler(ITransactionDataSource transactionDataSource)
    : IResultHandler<SearchTransactionByIdQuery, SearchTransactionByIdResponse>
{
    public async Task<Result<SearchTransactionByIdResponse>> Handle(
        SearchTransactionByIdQuery request,
        CancellationToken cancellationToken
    )
    {
        var transaction = await transactionDataSource.SearchTransactionByIdAsync(
            request.Id,
            cancellationToken
        );

        if (transaction is null)
        {
            return Result<SearchTransactionByIdResponse>.Failure(
                Error.NotFound(
                    code: nameof(ErrorType.NotFound),
                    message: ErrorCatalog.TransactionNotFound
                )
            );
        }

        return Result<SearchTransactionByIdResponse>.Success(
            SearchTransactionByIdResponse.FromModel(transaction)
        );
    }
}
