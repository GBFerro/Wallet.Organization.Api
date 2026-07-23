using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.RequestDTO.v1.Data;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Entities;
using Wallet.Organization.Infrastructure.Data.Mapper.v1;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class TransactionDataSource(AppDbContext context)
    : DataSourceBase,
        ITransactionDataSource
{
    public async Task<TransactionModel> CreateTransactionAsync(
        TransactionModel transactionModel,
        CancellationToken cancellationToken = default
    )
    {
        var transaction = TransactionMapper.ToEntity(transactionModel);

        var entry = await context.Transactions.AddAsync(transaction, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return TransactionMapper.ToDomain(entry.Entity);
    }

    public async Task<IEnumerable<TransactionModel>> SearchTransactionsAsync(
        TransactionFilters filters,
        CancellationToken cancellationToken = default
    )
    {
        return await ExecuteAsync(async () =>
        {
            var query = context
                .Transactions.Include<Transaction, Bank>(t => t.Payment.BankInfo)
                .AsNoTracking()
                .AsQueryable();

            if (!filters.Type.Equals(TransactionType.None))
            {
                query = query.Where(t => t.Type == filters.Type);
            }

            if (!filters.PaymentType.Equals(PaymentMethodType.None))
            {
                query = query.Where(t => t.Payment.Method == filters.PaymentType);
            }

            var list = await query.ToListAsync();

            return list;
        });
    }

    public async Task<TransactionModel> SearchTransactionsAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await context
                .Transactions.Include<Transaction, Bank>(t => t.Payment.BankInfo)
                .AsNoTracking()
                .ToListAsync();

            if (!entry.Any())
            {
                return Enumerable.Empty<Transaction>();
            }

            return entry;
        });
    }

    public async Task<TransactionModel> SearchTransactionByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await ExecuteAsync(async () =>
        {
            var transaction = await context
                .Transactions.Include(t => t.Payment.BankInfo)
                .SingleOrDefaultAsync(t => t.Id.Equals(id));

            return transaction;
        });
    }

    public async Task<bool> DeleteTransactionAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await ExecuteAsync(async () =>
        {
            var deletedCount = await context
                .Transactions.Where(t => t.Id.Equals(id))
                .Include(t => t.Payment.BankInfo)
                .ExecuteDeleteAsync();

            return deletedCount > 0;
        });
    }

    public async Task<bool> UpdateTransactionAsync(
        Guid id,
        TransactionModel transactionCommand,
        CancellationToken cancellationToken = default
    )
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await context
                .Transactions.Include(t => t.Payment.BankInfo)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (entry is null)
            {
                return false;
            }

            // entry.Type = transactionCommand.Type;
            // entry.Description = transactionCommand.Description;
            // entry.Date = transactionCommand.Date;

            entry.Payment.Currency = transactionCommand.Payment.Currency;
            entry.Payment.Method = transactionCommand.Payment.Method;
            entry.Payment.Amount = transactionCommand.Payment.Amount;

            entry.Payment.BankInfo.Card = transactionCommand.Payment.BankInfo.Card;
            entry.Payment.BankInfo.Name = transactionCommand.Payment.BankInfo.Name;

            await context.SaveChangesAsync();

            return true;
        });
    }
}
