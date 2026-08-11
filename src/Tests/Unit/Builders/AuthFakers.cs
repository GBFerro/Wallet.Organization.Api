using Bogus;
using Wallet.Organization.Domain.Command.v1.SignUp;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Builders;

public static class AuthFakers
{
    private const int Seed = 20260810;

    public static Faker<SignUpCommand> SignUp() =>
        new Faker<SignUpCommand>("pt_BR")
            .UseSeed(Seed)
            .CustomInstantiator(f => new SignUpCommand
            {
                Email = f.Internet.Email(),
                Username = f.Internet.UserName(),
                Password = "Str0ng" + f.Random.AlphaNumeric(10),
            });

    public static UserModel PersistedFrom(
        SignUpCommand command,
        string passwordHash = "PERSISTED-HASH",
        string salt = "0A1B2CFF",
        Role role = Role.User
    ) =>
        UserModel.Restore(
            id: Guid.Parse("11111111-2222-3333-4444-555555555555"),
            email: command.Email,
            username: command.Username,
            passwordHash: passwordHash,
            salt: salt,
            role: role,
            createdAt: new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc)
        );
}
