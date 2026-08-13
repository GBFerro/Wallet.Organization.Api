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

    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshTokenSession> RefreshTokenSessions =>
        Set<RefreshTokenSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder
            .Entity<Transaction>()
            .HasQueryFilter(t => t.UserId == _userContext.UserId);

        modelBuilder
            .Entity<Payment>()
            .HasQueryFilter(p => p.Transaction!.UserId == _userContext.UserId);

        modelBuilder
            .Entity<Bank>()
            .HasQueryFilter(b => b.Payment!.Transaction!.UserId == _userContext.UserId);

        // RefreshTokenSession carries a UserId but must stay unfiltered, like User:
        // the refresh endpoint is anonymous, so there is no UserId on the context yet
        // and a tenant filter would make every lookup miss.
    }

    protected override void ConfigureConventions(
        ModelConfigurationBuilder configurationBuilder
    )
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<TransactionType>().HaveConversion<string>();
        configurationBuilder.Properties<PaymentMethodType>().HaveConversion<string>();
        configurationBuilder.Properties<CardType>().HaveConversion<string>();
        configurationBuilder.Properties<RecurrenceType>().HaveConversion<string>();
        configurationBuilder.Properties<Role>().HaveConversion<string>();
    }
}
