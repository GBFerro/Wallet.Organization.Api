using NSubstitute;
using Shouldly;
using Wallet.Organization.Domain.Command.v1.DeleteTransaction;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.DeleteTransaction;

public sealed class DeleteTransactionHandlerTest
{
    private readonly ITransactionDataSource _dataSource =
        Substitute.For<ITransactionDataSource>();
    private readonly DeleteTransactionHandler _sut;

    public DeleteTransactionHandlerTest() =>
        _sut = new DeleteTransactionHandler(_dataSource);

    private void DataSourceReturns(bool deleted) =>
        _dataSource
            .DeleteTransactionAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(deleted);

    [Fact]
    public async Task Handle_WhenTransactionIsDeleted_ShouldReturnSuccessWithDeletedTrue()
    {
        DataSourceReturns(deleted: true);

        var result = await _sut.Handle(
            new DeleteTransactionCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeTrue();
        result.Data.Deleted.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_ShouldPassTheRequestedIdToTheDataSource()
    {
        var id = Guid.NewGuid();
        DataSourceReturns(deleted: true);

        await _sut.Handle(
            new DeleteTransactionCommand { Id = id },
            TestContext.Current.CancellationToken
        );

        await _dataSource
            .Received(1)
            .DeleteTransactionAsync(id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenNothingWasDeleted_ShouldStillReturnSuccess()
    {
        DataSourceReturns(deleted: false);

        var result = await _sut.Handle(
            new DeleteTransactionCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken
        );

        result.IsSuccess.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
        result.Data.Deleted.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_ShouldForwardCancellationTokenToDataSource()
    {
        using var cts = new CancellationTokenSource();
        DataSourceReturns(deleted: true);

        await _sut.Handle(
            new DeleteTransactionCommand { Id = Guid.NewGuid() },
            cts.Token
        );

        await _dataSource
            .Received(1)
            .DeleteTransactionAsync(Arg.Any<Guid>(), cts.Token);
    }
}
