using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.CreateTransaction;

public sealed class CreateTransactionValidatorTests : UnitTestBase
{
    private readonly CreateTransactionValidator _sut = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Should_HaveError_When_DescriptionIsEmptyOrWhitespace(string description)
    {
        // Arrange
        var cmd = new CreateTransactionCommand
        {
            Description = description,
            Date = new DateOnly(2025, 1, 15),
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Should_HaveError_When_DescriptionIsNull()
    {
        // Arrange
        var cmd = new CreateTransactionCommand
        {
            Description = null!,
            Date = new DateOnly(2025, 1, 15),
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Should_NotHaveError_When_DescriptionIsOneChar()
    {
        // Arrange
        var cmd = new CreateTransactionCommand
        {
            Description = "x",
            Date = new DateOnly(2025, 1, 15),
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Should_NotHaveError_When_DescriptionIsExactly250Chars()
    {
        // Arrange
        var description = new string('a', 250);
        var cmd = new CreateTransactionCommand
        {
            Description = description,
            Date = new DateOnly(2025, 1, 15),
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Should_HaveError_When_DescriptionIs251Chars()
    {
        // Arrange
        var description = new string('a', 251);
        var cmd = new CreateTransactionCommand
        {
            Description = description,
            Date = new DateOnly(2025, 1, 15),
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Description);
    }

    [Fact]
    public void Should_NotHaveError_When_DateIsValid()
    {
        // Arrange — DateOnly has no null state; a non-default value is the only "valid" case.
        var cmd = new CreateTransactionCommand
        {
            Description = "Café",
            Date = new DateOnly(2025, 1, 15),
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Date);
    }

    [Fact]
    public void Should_HaveError_When_DateIsDefault()
    {
        // Arrange — default(DateOnly) is 0001-01-01. FluentValidation's NotEmpty on
        // a value type compares against default(T), so default(DateOnly) fails.
        var cmd = new CreateTransactionCommand
        {
            Description = "Café",
            Date = default,
            Payment = new CreateTransactionCommand.PaymentCommand(),
        };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Date);
    }
}
