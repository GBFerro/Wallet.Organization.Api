using Shouldly;
using Wallet.Organization.Domain.Command.v1.SignUp;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.SignUp;

public class SignUpResponseTest
{
    [Fact]
    public void FromModel_ShouldCopyEveryPublicUserField()
    {
        var user = UserModel.Restore(
            id: Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            email: "ada@wallet.dev",
            username: "ada",
            passwordHash: "HASH",
            salt: "0A1B",
            role: Role.Admin,
            createdAt: new DateTime(2026, 3, 4, 12, 0, 0, DateTimeKind.Utc)
        );

        var response = SignUpResponse.FromModel(user);

        response.Id.ShouldBe(user.Id);
        response.Email.ShouldBe(user.Email);
        response.Username.ShouldBe(user.Username);
        response.Role.ShouldBe(user.Role);
        response.CreatedAt.ShouldBe(user.CreatedAt);
    }

    [Fact]
    public void FromModel_ShouldNotExposeCredentialFields()
    {
        var propertyNames = typeof(SignUpResponse)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();

        propertyNames.ShouldNotContain(nameof(UserModel.PasswordHash));
        propertyNames.ShouldNotContain(nameof(UserModel.Salt));
        propertyNames.ShouldBe(
            [
                nameof(SignUpResponse.Id),
                nameof(SignUpResponse.Username),
                nameof(SignUpResponse.Email),
                nameof(SignUpResponse.Role),
                nameof(SignUpResponse.CreatedAt),
            ],
            ignoreOrder: true
        );
    }

    [Fact]
    public void FromModel_ShouldBeValueEqualForTheSameUser()
    {
        var user = AuthFakers.PersistedFrom(AuthFakers.SignUp().Generate());

        SignUpResponse.FromModel(user).ShouldBe(SignUpResponse.FromModel(user));
    }
}
