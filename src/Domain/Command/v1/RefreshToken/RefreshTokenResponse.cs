using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public class RefreshTokenResponse
{
    public required string AccessToken { get; init; }

    public required string RefreshToken { get; init; }

    public required string Username { get; init; }

    public required string Email { get; init; }

    public static RefreshTokenResponse From(UserModel user, AuthTokens tokens) =>
        new()
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            Username = user.Username,
            Email = user.Email,
        };
}
