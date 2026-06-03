namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInResponse
{
    public string AccessToken { get; set; }

    public string RefreshToken { get; set; }

    public string Username { get; set; }

    public string Email { get; set; }
}
