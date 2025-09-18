using MediatR;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionHandler : IRequestHandler<DeleteTransactionCommand, Unit>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public DeleteTransactionHandler(ITransactionDataSource postgresDataSource)
    {
        _postgresDataSource = postgresDataSource;
    }
    public async Task<Unit> Handle(DeleteTransactionCommand request, CancellationToken cancellationToken)
    {
        await _postgresDataSource.DeleteTransaction(request.Id);

        return Unit.Value;
    }
}
