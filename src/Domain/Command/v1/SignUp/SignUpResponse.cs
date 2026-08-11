using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Command.v1.SignUp;

public sealed record SignUpResponse
{
    public Guid Id { get; set; }

    public required string Username { get; set; }

    public required string Email { get; set; }

    public Role Role { get; set; }

    public DateTime CreatedAt { get; set; }

    public static SignUpResponse FromModel(UserModel model)
    {
        return new SignUpResponse
        {
            Id = model.Id,
            Username = model.Username,
            Email = model.Email,
            Role = model.Role,
            CreatedAt = model.CreatedAt,
        };
    }
}
