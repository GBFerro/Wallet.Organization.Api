using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Query.v1.SearchTransactionById;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Query.v1.SearchTransactionById;

public sealed class SearchTransactionByIdValidatorTests : UnitTestBase
{
    private readonly SearchTransactionByIdValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_QueryIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var query = new SearchTransactionByIdQuery(Guid.NewGuid());

        // Act
        var result = _sut.TestValidate(query);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
