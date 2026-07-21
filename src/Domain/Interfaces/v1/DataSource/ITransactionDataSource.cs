using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.RequestDTO.v1.Data;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface ITransactionDataSource
{
    Task<IEnumerable<Transaction>> SearchTransactionsAsync(TransactionFilters filter);

    Task<IEnumerable<Transaction>> SearchTransactionsAsync();

    Task<Transaction> SearchTransactionByIdAsync(Guid id);

    Task<Transaction> CreateTransactionAsync(Transaction transactionCommand);

    Task<bool> UpdateTransactionAsync(Guid id, Transaction transactionCommand);

    Task<bool> DeleteTransactionAsync(Guid id);
}
