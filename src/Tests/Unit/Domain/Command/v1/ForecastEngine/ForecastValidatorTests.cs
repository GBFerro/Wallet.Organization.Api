using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.ForecastEngine;

public sealed class ForecastValidatorTests : UnitTestBase
{
    private readonly ForecastValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_CommandIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var cmd = new ForecastCommand { Period = PeriodEnum.Year };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
