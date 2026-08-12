namespace Wallet.Organization.Infrastructure.Data.Seed;

public sealed record SeedReport(int Users, int Transactions, bool Skipped)
{
    public static SeedReport SkippedBecauseDataExists() =>
        new(Users: 0, Transactions: 0, Skipped: true);
}
