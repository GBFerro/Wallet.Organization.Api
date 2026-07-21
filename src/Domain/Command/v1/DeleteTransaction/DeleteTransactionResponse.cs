namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public class DeleteTransactionResponse
{
    public bool Deleted { get; set; }

    public static DeleteTransactionResponse FromEntity(bool deleted)
    {
        return new DeleteTransactionResponse() { Deleted = deleted };
    }
}
