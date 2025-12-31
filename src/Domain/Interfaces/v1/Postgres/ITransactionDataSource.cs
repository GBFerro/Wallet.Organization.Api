using Wallet.Organization.Domain.Entities.v1;

namespace Wallet.Organization.Domain.Interfaces.v1.Postgres;

public interface ITransactionDataSource
{
    Task<IEnumerable<Transaction>> SearchTransactionsAsync();

    Task<Transaction> SearchTransactionByIdAsync(Guid id);

    Task<Transaction> CreateTransactionAsync(Transaction transactionCommand);

    Task<bool> UpdateTransactionAsync(Guid id, Transaction transactionCommand);

    Task<bool> DeleteTransactionAsync(Guid id);
}
