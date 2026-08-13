using System.Runtime.InteropServices;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Shared.v1.ValueObjects;

[StructLayout(LayoutKind.Auto)]
public readonly record struct AuthTokens
{
    public string AccessToken { get; }
    public string RefreshToken { get; }
    public DateTime RefreshTokenExpiresAt { get; }

    private AuthTokens(
        string accessToken,
        string refreshToken,
        DateTime refreshTokenExpiresAt
    ) =>
        (AccessToken, RefreshToken, RefreshTokenExpiresAt) = (
            accessToken,
            refreshToken,
            refreshTokenExpiresAt
        );

    public static AuthTokens Create(
        string accessToken,
        string refreshToken,
        DateTime refreshTokenExpiresAt
    )
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new ArgumentException(
                ErrorCatalog.AuthTokenRequired,
                nameof(accessToken)
            );
        }

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new ArgumentException(
                ErrorCatalog.AuthTokenRequired,
                nameof(refreshToken)
            );
        }

        return new AuthTokens(accessToken, refreshToken, refreshTokenExpiresAt);
    }
}
