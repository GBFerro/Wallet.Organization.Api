using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.RequestDTO.v1.Data;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Shared;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class TransactionDataSource : DataSourceBase, ITransactionDataSource
{
    private readonly AppDbContext _context;
    private readonly IUserContext _userContext;

    public TransactionDataSource(AppDbContext appContext, IUserContext userContext)
        : base()
    {
        _context = appContext;
        _userContext = userContext;
    }

    public async Task<Transaction> CreateTransactionAsync(
        Transaction transactionCommand
    )
    {
        return await ExecuteAsync(async () =>
        {
            transactionCommand.UserId = (Guid)_userContext.UserId;

            var entry = await _context.Transactions.AddAsync(transactionCommand);
            await _context.SaveChangesAsync();

            return entry.Entity;
        });
    }

    public async Task<IEnumerable<Transaction>> SearchTransactionsAsync(
        TransactionFilters filters
    )
    {
        return await ExecuteAsync(async () =>
        {
            var query = _context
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

    public async Task<IEnumerable<Transaction>> SearchTransactionsAsync()
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await _context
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

    public async Task<Transaction> SearchTransactionByIdAsync(Guid id)
    {
        return await ExecuteAsync(async () =>
        {
            var transaction = await _context
                .Transactions.Include(t => t.Payment.BankInfo)
                .SingleOrDefaultAsync(t => t.Id.Equals(id));

            return transaction;
        });
    }

    public async Task<bool> DeleteTransactionAsync(Guid id)
    {
        return await ExecuteAsync(async () =>
        {
            var deletedCount = await _context
                .Transactions.Where(t => t.Id.Equals(id))
                .Include(t => t.Payment.BankInfo)
                .ExecuteDeleteAsync();

            return deletedCount > 0;
        });
    }

    public async Task<bool> UpdateTransactionAsync(
        Guid id,
        Transaction transactionCommand
    )
    {
        return await ExecuteAsync(async () =>
        {
            var entry = await _context
                .Transactions.Include(t => t.Payment.BankInfo)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (entry is null)
            {
                return false;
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

            return true;
        });
    }
}
