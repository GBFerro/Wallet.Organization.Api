using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Services.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public class RefreshTokenHandler(
    IAuthDataSource authDataSource,
    IRefreshTokenSessionDataSource sessionDataSource,
    IJwtService jwtService,
    TimeProvider timeProvider
) : IResultHandler<RefreshTokenCommand, RefreshTokenResponse>
{
    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken
    )
    {
        if (jwtService.ValidateRefreshToken(request.RefreshToken) is not { } principal)
        {
            return Unauthorized(ErrorCatalog.AuthInvalidRefreshToken);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var session = await sessionDataSource.FindByTokenHashAsync(
            RefreshTokenHasher.Hash(request.RefreshToken),
            cancellationToken
        );

        if (session is null)
        {
            return Unauthorized(ErrorCatalog.AuthInvalidRefreshToken);
        }

        if (session.IsConsumed)
        {
            await sessionDataSource.RevokeFamilyAsync(
                session.SessionId,
                now,
                cancellationToken
            );

            return Unauthorized(ErrorCatalog.AuthRefreshTokenReused);
        }

        if (!session.IsActive(now))
        {
            return Unauthorized(ErrorCatalog.AuthInvalidRefreshToken);
        }

        var user = await authDataSource.FindUserByEmailAsync(
            principal.Email,
            cancellationToken
        );

        return user is null
            ? Unauthorized(ErrorCatalog.AuthUserNotFound)
            : await RotateAsync(user, session, now, cancellationToken);
    }

    private async Task<Result<RefreshTokenResponse>> RotateAsync(
        UserModel user,
        RefreshTokenSessionModel session,
        DateTime now,
        CancellationToken cancellationToken
    )
    {
        var tokens = jwtService.Issue(user, session.SessionId);

        session.Consume(now);

        await sessionDataSource.RotateAsync(
            session,
            RefreshTokenSessionModel.Create(
                userId: user.Id,
                sessionId: session.SessionId,
                tokenHash: RefreshTokenHasher.Hash(tokens.RefreshToken),
                createdAt: now,
                expiresAt: tokens.RefreshTokenExpiresAt
            ),
            cancellationToken
        );

        return Result<RefreshTokenResponse>.Success(
            RefreshTokenResponse.From(user, tokens)
        );
    }

    private static Result<RefreshTokenResponse> Unauthorized(string messageKey) =>
        Result<RefreshTokenResponse>.Failure(
            Error.Unauthorized(
                code: nameof(ErrorType.Unauthorized),
                message: messageKey
            )
        );
}
