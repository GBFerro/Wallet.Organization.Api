using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.SignUp;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.SignUp;

public sealed class SignUpValidatorTests : UnitTestBase
{
    private readonly SignUpValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_CommandIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var cmd = new SignUpCommand
        {
            Email = "user@example.com",
            Username = "user",
            Password = "P@ssw0rd!",
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
