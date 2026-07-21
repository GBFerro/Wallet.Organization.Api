using System.Net;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public class SearchTransactionByIdHandler
    : IResultHandler<SearchTransactionByIdQuery, SearchTransactionByIdResponse>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public SearchTransactionByIdHandler(ITransactionDataSource postgresDataSource)
    {
        _postgresDataSource = postgresDataSource;
    }

    public async Task<Result<SearchTransactionByIdResponse>> Handle(
        SearchTransactionByIdQuery request,
        CancellationToken cancellationToken
    )
    {
        var transaction = await _postgresDataSource.SearchTransactionByIdAsync(
            request.Id
        );

        if (transaction is null)
        {
            return Result<SearchTransactionByIdResponse>.Failure(
                new List<Error>
                {
                    Error.Custom(
                        HttpStatusCode.NotFound,
                        ErrorCatalog.TransactionNotFound
                    ),
                }
            );
        }

        return Result<SearchTransactionByIdResponse>.Success(
            (SearchTransactionByIdResponse)transaction
        );
    }
}
