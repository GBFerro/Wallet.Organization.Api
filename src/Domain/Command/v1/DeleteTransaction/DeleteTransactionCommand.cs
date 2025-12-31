using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionCommand : IResultRequest<DeleteTransactionResponse>
{
    public Guid Id { get; set; }
}
