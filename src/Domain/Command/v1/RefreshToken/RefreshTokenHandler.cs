using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public class RefreshTokenHandler(IAuthDataSource authDataSource, IJwtService jwtService)
    : IResultHandler<RefreshTokenCommand, RefreshTokenResponse>
{
    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken
    )
    {
        if (jwtService.ValidateRefreshToken(request.RefreshToken) is not { } principal)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Unauthorized(
                    code: nameof(ErrorType.Unauthorized),
                    message: ErrorCatalog.AuthInvalidRefreshToken
                )
            );
        }

        var user = await authDataSource.FindUserByEmailAsync(
            principal.Email,
            cancellationToken
        );

        if (user is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Unauthorized(
                    code: nameof(ErrorType.Unauthorized),
                    message: ErrorCatalog.AuthUserNotFound
                )
            );
        }

        var tokens = jwtService.Issue(user, principal.SessionId);

        return Result<RefreshTokenResponse>.Success(
            RefreshTokenResponse.From(user, tokens)
        );
    }
}
