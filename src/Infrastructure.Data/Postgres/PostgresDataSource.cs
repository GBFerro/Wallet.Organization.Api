using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Infrastructure.Data.Postgres;
public class PostgresDataSource : IPostgresDataSource
{
    private readonly AppDbContext _context;
    public PostgresDataSource(AppDbContext appContext)
    {
        _context = appContext;
    }

    public async Task<Transaction> CreateTransaction(Transaction transactionCommand)
    {
        try
        {
            var entry = await _context.Transaction.AddAsync(transactionCommand);

            await _context.SaveChangesAsync();

            return entry.Entity;
        }
        catch (Exception err)
        {
            throw;
        }
    }

    public async Task<IEnumerable<Transaction>> SearchTransactions()
    {
        try
        {
            var entry = _context.Transaction.Include(t => t.Payment.BankInfo);

            return [.. entry.AsNoTracking()];
        }
        catch (Exception err)
        {
            throw;
        }
    }
    public Task<bool> DeleteTransaction(Guid id, CancellationToken cancellationToken) => throw new NotImplementedException();
    public Task<Transaction> SearchTransactionById(Guid id) => throw new NotImplementedException();
    public Task<bool> UpdateTransaction(Guid id, Transaction transactionCommand) => throw new NotImplementedException();
}
