using System.Globalization;
using Wallet.Organization.Infrastructure.Data.Seed;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class SeedExtensions
{
    private const string SeedFlag = "--seed";
    private const string ResetFlag = "--reset";

    // Registered unconditionally, but unreachable without the CLI flag below: nothing
    // in the HTTP surface resolves DatabaseSeeder.
    public static IServiceCollection AddSeeder(this IServiceCollection services)
    {
        services.AddScoped<DatabaseSeeder>();

        return services;
    }

    public static bool WantsSeed(this string[] args) => args.Contains(SeedFlag);

    public static async Task RunSeedAsync(this WebApplication app, string[] args)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();

        var report = await seeder.SeedAsync(
            reset: args.Contains(ResetFlag),
            app.Lifetime.ApplicationStopping
        );

        if (report.Skipped)
        {
            Console.WriteLine(
                $"seed skipped: the database already has users. Re-run with {SeedFlag} {ResetFlag} to wipe and rebuild."
            );

            return;
        }

        var users = report.Users.ToString(CultureInfo.InvariantCulture);
        var transactions = report.Transactions.ToString(CultureInfo.InvariantCulture);

        Console.WriteLine($"seeded {users} users and {transactions} transactions.");
        Console.WriteLine(
            $"every account signs in with the password {DatabaseSeeder.Password}"
        );
    }
}
