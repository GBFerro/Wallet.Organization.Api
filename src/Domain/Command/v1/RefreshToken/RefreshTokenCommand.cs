using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public sealed record RefreshTokenCommand : IResultRequest<RefreshTokenResponse>
{
    public required string RefreshToken { get; init; }
}
