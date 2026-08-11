using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Command.v1.SignUp;

public class SignUpHandler(
    IAuthDataSource authDataSource,
    IPasswordHasher passwordHasher
) : IResultHandler<SignUpCommand, SignUpResponse>
{
    public async Task<Result<SignUpResponse>> Handle(
        SignUpCommand request,
        CancellationToken cancellationToken
    )
    {
        if (
            await authDataSource.IsEmailRegisteredAsync(
                request.Email,
                cancellationToken
            )
        )
        {
            return Result<SignUpResponse>.Failure(
                Error.Conflict(
                    code: nameof(ErrorType.Conflict),
                    message: ErrorCatalog.AuthEmailAlreadyExists
                )
            );
        }

        var credential = passwordHasher.Hash(request.Password);
        UserModel newUser = UserModel.Create(
            email: request.Email,
            passwordHash: credential.Hash,
            role: Role.User,
            salt: credential.Salt,
            username: request.Username
        );

        var user = await authDataSource.SignUpAsync(newUser, cancellationToken);

        return Result<SignUpResponse>.Success(SignUpResponse.FromModel(user));
    }
}
