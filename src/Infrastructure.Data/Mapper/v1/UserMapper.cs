using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Entities;

namespace Wallet.Organization.Infrastructure.Data.Mapper.v1;

public static class UserMapper
{
    public static User ToEntity(UserModel user) =>
        new()
        {
            Id = user.Id,
            Email = user.Email,
            Username = user.Username,
            PasswordHash = user.PasswordHash,
            Salt = user.Salt,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
        };

    public static UserModel ToDomain(User e) =>
        UserModel.Restore(
            e.Id,
            e.Email,
            e.Username,
            e.PasswordHash,
            e.Salt,
            e.Role,
            e.CreatedAt
        );
}
