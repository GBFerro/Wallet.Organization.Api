using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInCommand : IResultRequest<SignInResponse>
{
    public required string Email { get; set; }

    public required string Password { get; set; }
}
