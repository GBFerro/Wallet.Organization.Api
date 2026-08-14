using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.DeleteTransaction;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.DeleteTransaction;

public sealed class DeleteTransactionValidatorTest
{
    private readonly DeleteTransactionValidator _sut = new();

    [Fact]
    public void Validate_WhenIdIsProvided_ShouldPass()
    {
        var result = _sut.Validate(
            new DeleteTransactionCommand { Id = Guid.NewGuid() }
        );

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFailAsRequired()
    {
        var result = _sut.Validate(new DeleteTransactionCommand { Id = Guid.Empty });

        result.IsValid.ShouldBeFalse();
        result.Errors[0].ErrorCode.ShouldBe(ErrorCatalog.TransactionIdRequired);
    }
}
