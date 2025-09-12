using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder
            .Entity<Transaction>()
            .HasOne(t => t.Payment)
            .WithOne(t => t.Transaction)
            .HasForeignKey<Transaction>(t => t.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Payment>()
            .HasOne(p => p.BankInfo)
            .WithOne(p => p.Payment)
            .HasForeignKey<Payment>(p => p.BankInfoId)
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

    public DbSet<Transaction> Transaction { get; set; }
    public DbSet<Payment> Payment { get; set; }
    public DbSet<Bank> Bank { get; set; }
}