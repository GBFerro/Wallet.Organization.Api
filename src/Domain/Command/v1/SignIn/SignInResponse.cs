using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInResponse
{
    public string? AccessToken { get; set; }

    public string? RefreshToken { get; set; }

    public string? Username { get; set; }

    public string? Email { get; set; }

    public static SignInResponse From(UserModel user, AuthTokens tokens) =>
        new()
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            Username = user.Username,
            Email = user.Email,
        };
}
