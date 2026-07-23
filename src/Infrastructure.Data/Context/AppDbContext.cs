using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Infrastructure.Data.Entities;

namespace Wallet.Organization.Infrastructure.Data.Context;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IUserContext userContext
) : DbContext(options)
{
    private readonly IUserContext _userContext = userContext;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder
            .Entity<User>()
            .HasMany(u => u.Transactions)
            .WithOne(t => t.User)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transaction>().HasIndex(t => t.UserId);

        modelBuilder
            .Entity<Transaction>()
            .HasQueryFilter(t => t.UserId.Equals(_userContext.UserId))
            .HasOne(t => t.Payment)
            .WithOne(t => t.Transaction)
            .HasForeignKey<Payment>(p => p.TransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Payment>()
            .HasQueryFilter(p => p.Transaction.UserId.Equals(_userContext.UserId))
            .HasOne(p => p.BankInfo)
            .WithOne(p => p.Payment)
            .HasForeignKey<Bank>(p => p.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Payment>().Property(p => p.Currency).HasDefaultValue("BRL");

        modelBuilder
            .Entity<Bank>()
            .HasQueryFilter(b =>
                b.Payment.Transaction.UserId.Equals(_userContext.UserId)
            );
    }

    protected override void ConfigureConventions(
        ModelConfigurationBuilder configurationBuilder
    )
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<TransactionType>().HaveConversion<string>();

        configurationBuilder.Properties<PaymentMethodType>().HaveConversion<string>();

        configurationBuilder.Properties<CardType>().HaveConversion<string>();
    }

    public DbSet<Transaction> Transactions { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
}
