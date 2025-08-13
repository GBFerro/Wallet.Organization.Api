using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Wallet.Organization.Domain.Entities.v1;
namespace Wallet.Organization.Api.Controller;

public static class TransactionEndpoints
{
    public static void MapTransactionEndpoints (this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Transaction").WithTags(nameof(Transaction));

        group.MapGet("/", async (AppDbContext db) =>
        {
            return await db.Transaction.ToListAsync();
        })
        .WithName("GetAllTransactions")
        .WithOpenApi();

        group.MapGet("/{id}", async Task<Results<Ok<Transaction>, NotFound>> (Guid id, AppDbContext db) =>
        {
            return await db.Transaction.AsNoTracking()
                .FirstOrDefaultAsync(model => model.Id == id)
                is Transaction model
                    ? TypedResults.Ok(model)
                    : TypedResults.NotFound();
        })
        .WithName("GetTransactionById")
        .WithOpenApi();

        group.MapPut("/{id}", async Task<Results<Ok, NotFound>> (Guid id, Transaction transaction, AppDbContext db) =>
        {
            var affected = await db.Transaction
                .Where(model => model.Id == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(m => m.Id, transaction.Id)
                    .SetProperty(m => m.PaymentId, transaction.PaymentId)
                    .SetProperty(m => m.Type, transaction.Type)
                    .SetProperty(m => m.Description, transaction.Description)
                    .SetProperty(m => m.Date, transaction.Date)
                    );
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("UpdateTransaction")
        .WithOpenApi();

        group.MapPost("/", async (Transaction transaction, AppDbContext db) =>
        {
            db.Transaction.Add(transaction);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Transaction/{transaction.Id}",transaction);
        })
        .WithName("CreateTransaction")
        .WithOpenApi();

        group.MapDelete("/{id}", async Task<Results<Ok, NotFound>> (Guid id, AppDbContext db) =>
        {
            var affected = await db.Transaction
                .Where(model => model.Id == id)
                .ExecuteDeleteAsync();
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
        .WithName("DeleteTransaction")
        .WithOpenApi();
    }
}
