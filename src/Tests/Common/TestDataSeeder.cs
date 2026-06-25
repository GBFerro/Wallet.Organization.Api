using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Security;

// AppDbContext lives in the global namespace — no using needed.
// ReSharper disable once CheckNamespace
namespace Wallet.Organization.Tests.Common;

public static class TestDataSeeder
{
    public static async Task<User> SeedUserAsync(
        AppDbContext ctx,
        IPasswordHasher passwordHasher,
        string? email = null,
        string? username = null,
        RoleEnum role = RoleEnum.User,
        string password = "Test@1234"
    )
    {
        email ??= $"user-{Guid.NewGuid():N}@test.local";
        username ??= $"user-{Guid.NewGuid():N}";

        var salt = Array.Empty<byte>();
        var hash = passwordHasher.Hash(password, ref salt);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            Username = username,
            PasswordHash = hash,
            Salt = Convert.ToHexString(salt),
            Role = role,
            CreatedAt = DateTime.UtcNow,
            Transactions = [],
        };

        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();
        return user;
    }

    public static async Task<Transaction> SeedTransactionAsync(
        AppDbContext ctx,
        Guid userId,
        Action<Transaction>? configure = null
    )
    {
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            Type = TransactionEnum.None,
            UserId = userId,
            Description = "Seeded test transaction",
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
        };

        configure?.Invoke(transaction);

        ctx.Transactions.Add(transaction);
        await ctx.SaveChangesAsync();
        return transaction;
    }
}
