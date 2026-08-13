using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Services.v1.Security;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInHandler(
    IAuthDataSource authDataSource,
    IRefreshTokenSessionDataSource sessionDataSource,
    IPasswordHasher passwordHasher,
    IJwtService jwtService,
    TimeProvider timeProvider
) : IResultHandler<SignInCommand, SignInResponse>
{
    public async Task<Result<SignInResponse>> Handle(
        SignInCommand request,
        CancellationToken cancellationToken
    )
    {
        var user = await authDataSource.FindUserByEmailAsync(
            request.Email,
            cancellationToken
        );

        if (user is null)
        {
            return Unauthorized(ErrorCatalog.AuthUserNotRegistered);
        }

        if (
            !passwordHasher.VerifyPassword(
                request.Password,
                user.PasswordHash,
                user.Salt
            )
        )
        {
            return Unauthorized(ErrorCatalog.AuthInvalidCredentials);
        }

        var sessionId = Guid.NewGuid();
        var tokens = jwtService.Issue(user, sessionId);

        await sessionDataSource.StartAsync(
            NewSession(user, sessionId, tokens),
            cancellationToken
        );

        return Result<SignInResponse>.Success(SignInResponse.From(user, tokens));
    }

    private RefreshTokenSessionModel NewSession(
        UserModel user,
        Guid sessionId,
        AuthTokens tokens
    ) =>
        RefreshTokenSessionModel.Create(
            userId: user.Id,
            sessionId: sessionId,
            tokenHash: RefreshTokenHasher.Hash(tokens.RefreshToken),
            createdAt: timeProvider.GetUtcNow().UtcDateTime,
            expiresAt: tokens.RefreshTokenExpiresAt
        );

    private static Result<SignInResponse> Unauthorized(string messageKey) =>
        Result<SignInResponse>.Failure(
            Error.Unauthorized(
                code: nameof(ErrorType.Unauthorized),
                message: messageKey
            )
        );
}
