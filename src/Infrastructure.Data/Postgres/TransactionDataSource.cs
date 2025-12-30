using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;
public class TransactionDataSource : DataSourceBase, ITransactionDataSource
{
    private readonly AppDbContext _context;
    private readonly IUserContext _userContext;

    public TransactionDataSource(
        AppDbContext appContext,
        INotificationContext notificationContext,
        IUserContext userContext
    ) : base(notificationContext)
    {
        _context = appContext;
        _userContext = userContext;
    }

    public async Task<Transaction> CreateTransaction(Transaction transactionCommand)
    {
        return await ExecuteAsync(async () =>
        {
            transactionCommand.UserId = (Guid)_userContext.UserId;

            var entry = await _context.Transactions.AddAsync(transactionCommand);
            await _context.SaveChangesAsync();

            return entry.Entity;
        });
    }

    public async Task<IEnumerable<Transaction>> SearchTransactions()
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await _context.Transactions
                .Include(t => t.Payment.BankInfo).AsNoTracking().ToListAsync();

            if (entry is null)
            {
                _notificationContext.AddError(Error.NotFound(ErrorCatalog.TransactionNotFound));
                return null;
            }

            return entry;
        });
    }

    public async Task<Transaction> SearchTransactionById(Guid id)
    {
        return await ExecuteAsync(async () =>
        {
            var transaction = await _context.Transactions
                .SingleOrDefaultAsync(t => t.Id.Equals(id));

            if (transaction is null)
            {
                _notificationContext.AddError(Error.NotFound(ErrorCatalog.TransactionNotFound));
                return null;
            }

            return transaction;
        });
    }

    public async Task DeleteTransaction(Guid id)
    {
        await ExecuteAsync(() => _context.Transactions
            .Where(t => t.Id.Equals(id))
            .Include(t => t.Payment.BankInfo)
            .ExecuteDeleteAsync()
        );
    }

    public async Task UpdateTransaction(Guid id, Transaction transactionCommand)
    {
        await ExecuteAsync(async () =>
        {
            var entry = await _context.Transactions
                .Include(t => t.Payment.BankInfo)
                .FirstOrDefaultAsync(t => t.Id.Equals(id));

            if (entry is null)
            {
                _notificationContext.AddError(Error.NotFound(ErrorCatalog.TransactionNotFound));
                return;
            }
            entry.Type = transactionCommand.Type;
            entry.Description = transactionCommand.Description;
            entry.Date = transactionCommand.Date;

            entry.Payment.Currency = transactionCommand.Payment.Currency;
            entry.Payment.Method = transactionCommand.Payment.Method;
            entry.Payment.Amount = transactionCommand.Payment.Amount;

            entry.Payment.BankInfo.Card = transactionCommand.Payment.BankInfo.Card;
            entry.Payment.BankInfo.Name = transactionCommand.Payment.BankInfo.Name;

            await _context.SaveChangesAsync();
        });
    }
}
