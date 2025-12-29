using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Context;

public sealed class AppDbContext : DbContext
{
    private readonly IUserContext _userContext;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        IUserContext userContext
    ) : base(options)
    {
        _userContext = userContext;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>()
            .HasMany(u => u.Transactions)
            .WithOne(t => t.User)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Transaction>()
            .HasQueryFilter(t =>
                t.UserId.Equals(_userContext.UserId)
            )
            .HasOne(t => t.Payment)
            .WithOne(t => t.Transaction)
            .HasForeignKey<Payment>(p => p.TransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Payment>()
            .HasOne(p => p.BankInfo)
            .WithOne(p => p.Payment)
            .HasForeignKey<Bank>(p => p.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Payment>()
            .Property(p => p.Currency)
            .HasDefaultValue("BRL");
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder
            .Properties<TransactionEnum>()
            .HaveConversion<string>();

        configurationBuilder
            .Properties<PaymentMethodEnum>()
            .HaveConversion<string>();

        configurationBuilder
            .Properties<CardEnum>()
            .HaveConversion<string>();
    }

    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Bank> Banks { get; set; }
    public DbSet<User> Users { get; set; }
}
