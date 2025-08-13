using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Entities.v1;

public sealed class AppDbContext : DbContext
{
    protected readonly IConfiguration Configuration;

    public AppDbContext(IConfiguration configuration, DbContextOptions<AppDbContext> options) : base(options)
    {
        Configuration = configuration;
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

    public DbSet<Transaction> Transaction { get; set; }
    public DbSet<Payment> Payment { get; set; }
    public DbSet<Bank> Bank { get; set; }
}