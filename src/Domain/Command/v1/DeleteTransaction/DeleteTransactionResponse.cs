namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionResponse
{
    public bool Deleted { get; set; }

    public static implicit operator DeleteTransactionResponse(bool deleted)
    {
        return new DeleteTransactionResponse() { Deleted = deleted };
    }
}
