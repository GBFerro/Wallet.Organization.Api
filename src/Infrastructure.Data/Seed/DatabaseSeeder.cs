using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Mapper.v1;

namespace Wallet.Organization.Infrastructure.Data.Seed;

// Development-only sample data. Rows are built through the domain factories and
// mapped with the production mappers, so the generated mass cannot violate an
// invariant that TransactionModel or PaymentModel enforces.
public sealed class DatabaseSeeder(
    AppDbContext context,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider
)
{
    public const string Password = "teste";
    private const string Currency = "BRL";
    private const int RandomSeed = 20260811;
    private const int HistoryInDays = 180;

    private static readonly (
        string Email,
        string Username,
        Role Role,
        int Volume
    )[] Accounts =
    [
        ("ada@wallet.dev", "ada", Role.User, 90),
        ("grace@wallet.dev", "grace", Role.User, 70),
        ("linus@wallet.dev", "linus", Role.Admin, 40),
    ];

    private static readonly string[] ExpenseDescriptions =
    [
        "Mercado do mês",
        "Aluguel",
        "Conta de luz",
        "Internet fibra",
        "Assinatura de streaming",
        "Farmácia",
        "Combustível",
        "Almoço no restaurante",
        "Academia",
        "Seguro do carro",
        "Manutenção da casa",
        "Passagem aérea",
    ];

    private static readonly string[] IncomeDescriptions =
    [
        "Salário",
        "Projeto freelance",
        "Dividendos",
        "Reembolso de despesa",
        "Venda de item usado",
    ];

    private static readonly string[] InvestmentDescriptions =
    [
        "Aporte em CDB",
        "Compra de ações",
        "Tesouro Selic",
        "Fundo imobiliário",
    ];

    private static readonly string[] BankNames =
    [
        "Nubank",
        "Itaú",
        "Bradesco",
        "Banco do Brasil",
        "Inter",
        "C6 Bank",
    ];

    private static readonly PaymentMethodType[] Methods =
    [
        PaymentMethodType.Pix,
        PaymentMethodType.Cash,
        PaymentMethodType.CreditCard,
        PaymentMethodType.DebitCard,
        PaymentMethodType.Other,
    ];

    private static readonly CardType[] Cards =
    [
        CardType.Physical,
        CardType.Virtual,
        CardType.Prepaid,
        CardType.NonStop,
        CardType.Ticket,
    ];

    public async Task<SeedReport> SeedAsync(
        bool reset,
        CancellationToken cancellationToken = default
    )
    {
        await context.Database.MigrateAsync(cancellationToken);

        if (reset)
        {
            await context.Database.ExecuteSqlRawAsync(
                """TRUNCATE "Users", "Transactions" RESTART IDENTITY CASCADE;""",
                cancellationToken
            );
        }
        else if (await context.Users.AnyAsync(cancellationToken))
        {
            return SeedReport.SkippedBecauseDataExists();
        }

        var random = new Random(RandomSeed);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var seededTransactions = 0;

        foreach (var account in Accounts)
        {
            var user = CreateUser(account.Email, account.Username, account.Role);
            context.Users.Add(UserMapper.ToEntity(user));

            for (var i = 0; i < account.Volume; i++)
            {
                var transaction = CreateTransaction(random, user.Id, today);
                context.Transactions.Add(TransactionMapper.ToEntity(transaction));
                seededTransactions++;
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        return new SeedReport(Accounts.Length, seededTransactions, Skipped: false);
    }

    private UserModel CreateUser(string email, string username, Role role)
    {
        var credential = passwordHasher.Hash(Password);

        return UserModel.Create(
            email: email,
            username: username,
            passwordHash: credential.Hash,
            salt: credential.Salt,
            role: role
        );
    }

    private static TransactionModel CreateTransaction(
        Random random,
        Guid userId,
        DateOnly today
    )
    {
        var type = PickType(random);

        return TransactionModel.Create(
            type: type,
            userId: userId,
            description: PickDescription(random, type),
            date: today.AddDays(-random.Next(HistoryInDays)),
            payment: CreatePayment(random, type)
        );
    }

    private static PaymentModel? CreatePayment(Random random, TransactionType type)
    {
        // Roughly one row in twelve carries no payment, so the nullable branch of the
        // read models shows up while clicking through Swagger instead of only in tests.
        if (random.Next(12) == 0)
        {
            return null;
        }

        var frequency =
            random.Next(4) == 0 ? RecurrenceType.Monthly : RecurrenceType.OneTime;
        var method = Methods[random.Next(Methods.Length)];

        return PaymentModel.Create(
            amount: PickAmount(random, type),
            frequency: frequency,
            method: method,
            currency: Currency,
            installment: frequency is RecurrenceType.Monthly
                ? random.Next(2, 13)
                : null,
            bankInfo: PickBank(random, method)
        );
    }

    private static BankModel? PickBank(Random random, PaymentMethodType method) =>
        method is PaymentMethodType.Cash || random.Next(5) == 0
            ? null
            : BankModel.Create(
                name: BankNames[random.Next(BankNames.Length)],
                card: Cards[random.Next(Cards.Length)]
            );

    private static TransactionType PickType(Random random) =>
        random.Next(10) switch
        {
            < 6 => TransactionType.Expense,
            < 9 => TransactionType.Income,
            _ => TransactionType.Investment,
        };

    private static string PickDescription(Random random, TransactionType type)
    {
        var pool = type switch
        {
            TransactionType.Income => IncomeDescriptions,
            TransactionType.Investment => InvestmentDescriptions,
            _ => ExpenseDescriptions,
        };

        return pool[random.Next(pool.Length)];
    }

    private static decimal PickAmount(Random random, TransactionType type)
    {
        var (minimum, maximum) = type switch
        {
            TransactionType.Income => (1_500, 12_000),
            TransactionType.Investment => (200, 5_000),
            _ => (15, 2_500),
        };

        return decimal.Round(random.Next(minimum * 100, maximum * 100) / 100m, 2);
    }
}
