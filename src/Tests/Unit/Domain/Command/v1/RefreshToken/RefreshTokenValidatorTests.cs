using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.RefreshToken;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.RefreshToken;

public sealed class RefreshTokenValidatorTests : UnitTestBase
{
    private readonly RefreshTokenValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_CommandIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var cmd = new RefreshTokenCommand { RefreshToken = "sample.refresh.token" };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
