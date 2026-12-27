using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.CreateCard;

public sealed class CreateCardHandler
    : IResultHandler<CreateCardCommand, CreateCardResponse>
{
    public async Task<Result<CreateCardResponse>> Handle(
        CreateCardCommand request,
        CancellationToken cancellationToken
    )
    {
        throw new NotImplementedException();
    }
}
