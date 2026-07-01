using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.DeleteTransaction;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.DeleteTransaction;

public sealed class DeleteTransactionValidatorTests : UnitTestBase
{
    private readonly DeleteTransactionValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_CommandIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var cmd = new DeleteTransactionCommand { Id = Guid.NewGuid() };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
