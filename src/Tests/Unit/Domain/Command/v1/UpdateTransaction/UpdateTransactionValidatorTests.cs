using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Command.v1.UpdateTransaction;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.UpdateTransaction;

public sealed class UpdateTransactionValidatorTests : UnitTestBase
{
    private readonly UpdateTransactionValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_CommandIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var cmd = new UpdateTransactionCommand
        {
            Id = Guid.NewGuid(),
            Description = "Café",
            Payment = new UpdateTransactionCommand.PaymentCommand
            {
                BankInfo = new CreateTransactionCommand.BankCommand { Name = "Bank" },
            },
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
