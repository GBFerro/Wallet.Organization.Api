using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.RequestDTO.v1.Data;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface ITransactionDataSource
{
    Task<IEnumerable<TransactionModel>> SearchTransactionsAsync(
        TransactionFilters filter,
        CancellationToken cancellationToken = default
    );

    Task<IEnumerable<TransactionModel>> SearchTransactionsAsync(
        CancellationToken cancellationToken = default
    );

    Task<TransactionModel> SearchTransactionByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );

    Task<TransactionModel> CreateTransactionAsync(
        TransactionModel transactionCommand,
        CancellationToken cancellationToken = default
    );

    Task<bool> UpdateTransactionAsync(
        Guid id,
        TransactionModel transactionCommand,
        CancellationToken cancellationToken = default
    );

    Task<bool> DeleteTransactionAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
}
