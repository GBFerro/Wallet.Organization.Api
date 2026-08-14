using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionHandler(
    ITransactionDataSource transactionDataSource,
    IUserContext userContext
) : IResultHandler<DeleteTransactionCommand, DeleteTransactionResponse>
{
    public async Task<Result<DeleteTransactionResponse>> Handle(
        DeleteTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var deleted = await transactionDataSource.DeleteTransactionAsync(
            request.Id,
            cancellationToken
        );

        return Result<DeleteTransactionResponse>.Success(
            DeleteTransactionResponse.FromEntity(deleted)
        );
    }
}
