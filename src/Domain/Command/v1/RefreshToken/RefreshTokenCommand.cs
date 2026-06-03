using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public class RefreshTokenCommand : IResultRequest<RefreshTokenResponse>
{
    public required string RefreshToken { get; set; }
}
