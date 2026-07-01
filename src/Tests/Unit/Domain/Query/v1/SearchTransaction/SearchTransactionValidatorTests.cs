using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Query.v1.SearchTransaction;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Query.v1.SearchTransaction;

public sealed class SearchTransactionValidatorTests : UnitTestBase
{
    private readonly SearchTransactionValidator _sut = new();

    [Fact]
    public void Should_BeValid_When_QueryIsMinimallyValid()
    {
        // Arrange — documents the current "no rules" state.
        var query = new SearchTransactionsQuery();

        // Act
        var result = _sut.TestValidate(query);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
