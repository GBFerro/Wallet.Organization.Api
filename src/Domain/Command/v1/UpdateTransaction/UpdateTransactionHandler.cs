using MediatR;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public class UpdateTransactionHandler : IRequestHandler<UpdateTransactionCommand, Unit>
{
    public async Task<Unit> Handle(UpdateTransactionCommand request, CancellationToken cancellationToken)
    {
        return Unit.Value;
    }
}