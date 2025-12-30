using FluentAssertions;
using NSubstitute;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Tests.TransactionCommand.CreateTransaction;

public class CreateTransactionHandlerTests
{
    private readonly ITransactionDataSource _dataSource;
    private readonly CreateTransactionHandler _handler;

    public CreateTransactionHandlerTests()
    {
        _dataSource = Substitute.For<ITransactionDataSource>();
        _handler = new CreateTransactionHandler(_dataSource);
    }

    [Fact]
    public async Task Handle_ShouldReturnResponse_WhenTransactionIsCreated()
    {
        var command = CreateTransactionCommandTest.CreateValidCommand();
        Transaction? persistedTransaction = CreateTransactionCommandTest.CreateTransactionEntity();
        _dataSource
            .CreateTransaction(Arg.Any<Transaction>())
            .Returns(persistedTransaction);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        persistedTransaction.Should().NotBeNull();
        persistedTransaction.Should().BeEquivalentTo(CreateTransactionHandler.MapTransaction(command), opt => opt.ExcludingMembersNamed("Id"));
        result.Should().BeEquivalentTo((CreateTransactionResponse)persistedTransaction);
    }
}
