using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public class SignInHandler(
    IAuthDataSource authDataSource,
    IPasswordHasher passwordHasher,
    IJwtService jwtService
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
            return Result<SignInResponse>.Failure(
                Error.Unauthorized(
                    code: nameof(ErrorType.Unauthorized),
                    message: ErrorCatalog.AuthUserNotRegistered
                )
            );
        }

        if (
            !passwordHasher.VerifyPassword(
                request.Password,
                user.PasswordHash,
                user.Salt
            )
        )
        {
            return Result<SignInResponse>.Failure(
                Error.Unauthorized(
                    code: nameof(ErrorType.Unauthorized),
                    message: ErrorCatalog.AuthInvalidCredentials
                )
            );
        }

        var tokens = jwtService.Issue(user, Guid.NewGuid());

        return Result<SignInResponse>.Success(SignInResponse.From(user, tokens));
    }
}
