using FluentAssertions;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.SignIn;

/// <summary>
///     Documents the current state of <see cref="SignInValidator"/>: it is NOT
///     an <c>AbstractValidator&lt;SignInCommand&gt;</c>, so <c>TestValidate</c>
///     cannot be used. This test asserts the type is constructable; if a future
///     refactor wires it up as an <c>AbstractValidator</c>, replace this assertion
///     with the standard <c>TestValidate(cmd).IsValid</c> pattern.
/// </summary>
public sealed class SignInValidatorTests : UnitTestBase
{
    [Fact]
    public void Should_BeConstructable_When_Instantiated()
    {
        // Arrange / Act
        var sut = new SignInValidator();

        // Assert
        sut.Should().NotBeNull();
    }
}
