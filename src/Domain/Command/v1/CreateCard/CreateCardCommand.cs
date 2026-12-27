using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.CreateCard;

public sealed record CreateCardCommand : IResultRequest<CreateCardResponse>
{
    public required string Issuer { get; set; }

    public required string Network { get; set; }

    public DateOnly DueDate { get; set; }

    public string MyProperty { get; set; }
}
