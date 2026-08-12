using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Query.v1.SearchTransactionById;

namespace Wallet.Organization.Tests.Unit.Domain.Query.v1.SearchTransactionById;

public sealed class SearchTransactionByIdValidatorTest
{
    private readonly SearchTransactionByIdValidator _sut = new();

    [Fact]
    public void Validate_WhenIdIsProvided_ShouldPass()
    {
        var result = _sut.Validate(new SearchTransactionByIdQuery(Guid.NewGuid()));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFailAsIdRequiredNotAsNotFound()
    {
        var result = _sut.Validate(new SearchTransactionByIdQuery(Guid.Empty));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].ErrorCode.ShouldBe(ErrorCatalog.TransactionIdRequired);
    }
}
