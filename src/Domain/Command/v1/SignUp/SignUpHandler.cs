using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Domain.Command.v1.SignUp;
public class SignUpHandler : IRequestHandler<SignUpCommand, SignUpResponse?>
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthDataSource _authDataSource;
    private readonly INotificationContext _notificationContext;


    public SignUpHandler(
        IPasswordHasher passwordHasher,
        IAuthDataSource authDataSource,
        INotificationContext notificationContext
    )
    {
        _passwordHasher = passwordHasher;
        _authDataSource = authDataSource;
        _notificationContext = notificationContext;
    }
    public async Task<SignUpResponse?> Handle(SignUpCommand request, CancellationToken cancellationToken)
    {
        byte[] salt = Array.Empty<byte>();

        if (!await ValidateUser(request))
        {
            _notificationContext.AddError(Error.Conflict);
            return null;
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
            Username = request.Username
        };

        var user = await _authDataSource.SignUpAsync(newUser);

        return new SignUpResponse();
    }

    private async Task<bool> ValidateUser(SignUpCommand request)
    {
        if (await _authDataSource.IsEmailRegisteredAsync(request.Email))
        {
            return false;
        }

        return true;
    }
}
