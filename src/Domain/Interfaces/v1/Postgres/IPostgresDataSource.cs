using Wallet.Organization.Domain.Entities.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.Postgres;

public interface IPostgresDataSource
{
    Task<IEnumerable<Transaction>> SearchTransactions();

    Task<Transaction> SearchTransactionById(Guid id);

    Task<Transaction> CreateTransaction(Transaction transactionCommand);

    Task<bool> UpdateTransaction(Guid id, Transaction transactionCommand);

    Task<bool> DeleteTransaction(Guid id, CancellationToken cancellationToken);
}
