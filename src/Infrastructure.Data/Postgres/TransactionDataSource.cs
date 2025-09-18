using Microsoft.EntityFrameworkCore;
using System.Net;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Infrastructure.Data.Postgres;
public class TransactionDataSource : ITransactionDataSource
{
    private readonly AppDbContext _context;
    private readonly INotificationContext _notificationContext;

    public TransactionDataSource(
        AppDbContext appContext,
        INotificationContext notificationContext
    )
    {
        _context = appContext;
        _notificationContext = notificationContext;
    }

    public async Task<Transaction> CreateTransaction(Transaction transactionCommand)
    {
        try
        {
            var entry = await _context.Transactions
                .AddAsync(transactionCommand);

            await _context.SaveChangesAsync();

            return entry.Entity;
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred while creating the transaction"));
            throw;
        }
    }

    public async Task<IEnumerable<Transaction>> SearchTransactions()
    {
        try
        {
            var entry = _context.Transactions
                .Include(t => t.Payment.BankInfo);

            return [.. entry.AsNoTracking()];
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred while searching all transactions"));
            throw;
        }
    }

    public async Task<Transaction> SearchTransactionById(Guid id)
    {
        try
        {
            var transaction = await _context.Transactions
                .FindAsync(id);
            return transaction;
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred while searching the transaction"));
            throw;
        }
    }

    public async Task DeleteTransaction(Guid id)
    {
        try
        {
            await _context.Transactions
                .Where(t => t.Id.Equals(id))
                .Include(t => t.Payment.BankInfo)
                .ExecuteDeleteAsync();
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred while searching the transaction"));
            throw;
        }
    }

    public async Task UpdateTransaction(Guid id, Transaction transactionCommand)
    {
        try
        {
            var entry = await _context.Transactions
                .Include(t => t.Payment.BankInfo)
                .FirstOrDefaultAsync(t => t.Id.Equals(id));

            if (entry is null)
            {
                _notificationContext.AddError(Error.NotFound);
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
        }
        catch (Exception err)
        {
            _notificationContext.AddError(new Error(HttpStatusCode.InternalServerError, "An error occurred while updating the transaction"));
            throw;
        }
    }
}
