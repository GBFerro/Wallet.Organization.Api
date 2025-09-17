using MediatR;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
}
