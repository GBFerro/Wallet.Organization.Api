namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public class UpdateTransactionResponse
{
    public bool Updated { get; set; }

    public static implicit operator UpdateTransactionResponse(bool updated)
    {
        return new UpdateTransactionResponse() { Updated = updated };
    }
}
