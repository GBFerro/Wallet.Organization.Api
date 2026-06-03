using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.SignUp;

public class SignUpHandler : IResultHandler<SignUpCommand, SignUpResponse>
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthDataSource _authDataSource;

    public SignUpHandler(IPasswordHasher passwordHasher, IAuthDataSource authDataSource)
    {
        _passwordHasher = passwordHasher;
        _authDataSource = authDataSource;
    }

    public async Task<Result<SignUpResponse>> Handle(
        SignUpCommand request,
        CancellationToken cancellationToken
    )
    {
        byte[] salt = Array.Empty<byte>();

        var test = await _authDataSource.IsEmailRegisteredAsync(request.Email);

        if ((await _authDataSource.IsEmailRegisteredAsync(request.Email)))
        {
            return Result<SignUpResponse>.Failure(
                Error.Conflict(ErrorCatalog.AuthEmailAlreadyExists)
            );
        }

        var hashPassword = _passwordHasher.Hash(request.Password, ref salt);
        User newUser = new User()
        {
            Email = request.Email,
            PasswordHash = hashPassword,
            Role = RoleEnum.User,
            CreatedAt = DateTime.UtcNow,
            Id = Guid.NewGuid(),
            Salt = Convert.ToHexString(salt),
            Username = request.Username,
        };

        var user = await _authDataSource.SignUpAsync(newUser);

        return Result<SignUpResponse>.Success(null);
    }
}
