using MediatR;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionHandler : IRequestHandler<DeleteTransactionCommand, bool>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public DeleteTransactionHandler(ITransactionDataSource postgresDataSource, IUserContext userContext)
    {
        _postgresDataSource = postgresDataSource;
    }
    public async Task<bool> Handle(DeleteTransactionCommand request, CancellationToken cancellationToken)
    {
        await _postgresDataSource.DeleteTransaction(request.Id);

        return true;
    }
}
