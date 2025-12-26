using MediatR;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInCommand : IRequest<SignInResponse?>
{
    public string Email { get; set; }

    public string Password { get; set; }
}
