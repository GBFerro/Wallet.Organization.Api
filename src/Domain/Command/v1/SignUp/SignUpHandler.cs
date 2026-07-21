using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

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
        byte[] salt = Array.Empty<byte>();

        var test = await authDataSource.IsEmailRegisteredAsync(request.Email);

        if ((await authDataSource.IsEmailRegisteredAsync(request.Email)))
        {
            return Result<SignUpResponse>.Failure(
                Error.Conflict(ErrorCatalog.AuthEmailAlreadyExists)
            );
        }

        var hashPassword = passwordHasher.Hash(request.Password, ref salt);
        User newUser = new User()
        {
            Email = request.Email,
            PasswordHash = hashPassword,
            Role = Role.User,
            CreatedAt = DateTime.UtcNow,
            Id = Guid.NewGuid(),
            Salt = Convert.ToHexString(salt),
            Username = request.Username,
        };

        var user = await authDataSource.SignUpAsync(newUser);

        return Result<SignUpResponse>.Success(null);
    }
}
