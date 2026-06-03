using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionHandler
    : IResultHandler<DeleteTransactionCommand, DeleteTransactionResponse>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public DeleteTransactionHandler(
        ITransactionDataSource postgresDataSource,
        IUserContext userContext
    )
    {
        _postgresDataSource = postgresDataSource;
    }

    public async Task<Result<DeleteTransactionResponse>> Handle(
        DeleteTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var deleted = await _postgresDataSource.DeleteTransactionAsync(request.Id);

        return Result<DeleteTransactionResponse>.Success(
            (DeleteTransactionResponse)deleted
        );
    }
}
