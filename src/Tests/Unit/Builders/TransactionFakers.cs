using Bogus;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Builders;

public static class TransactionFakers
{
    private const int Seed = 20260808;

    public static Faker<CreateTransactionCommand> Command(
        bool withBankInfo = true,
        RecurrenceType frequency = RecurrenceType.OneTime
    ) =>
        new Faker<CreateTransactionCommand>("pt_BR")
            .UseSeed(Seed)
            .CustomInstantiator(f => new CreateTransactionCommand
            {
                Type = f.PickRandom(TransactionType.Income, TransactionType.Expense),
                Description = f.Commerce.ProductDescription(),
                Date = DateOnly.FromDateTime(f.Date.RecentOffset(30).UtcDateTime),
                Payment = new CreateTransactionCommand.PaymentCommand
                {
                    Amount = f.Finance.Amount(1, 5_000),
                    Frequency = frequency,
                    Installment = InstallmentFor(f, frequency),
                    Currency = "BRL",
                    Method = f.PickRandom(
                        PaymentMethodType.CreditCard,
                        PaymentMethodType.Pix,
                        PaymentMethodType.DebitCard
                    ),
                    BankInfo = withBankInfo
                        ? new CreateTransactionCommand.BankCommand
                        {
                            Name = f.Company.CompanyName(),
                            Card = f.PickRandom(
                                CardType.Physical,
                                CardType.Virtual,
                                CardType.Prepaid
                            ),
                        }
                        : null,
                },
            });

    private static int? InstallmentFor(Faker f, RecurrenceType frequency) =>
        frequency is RecurrenceType.Monthly ? f.Random.Int(2, 12) : null;

    public static TransactionModel PersistedFrom(
        CreateTransactionCommand command,
        Guid userId
    ) =>
        TransactionModel.Create(
            type: command.Type,
            userId: userId,
            description: command.Description,
            date: command.Date,
            payment: PaymentModel.Create(
                amount: command.Payment.Amount,
                frequency: command.Payment.Frequency,
                installment: command.Payment.Installment,
                currency: command.Payment.Currency,
                method: command.Payment.Method,
                bankInfo: command.Payment.BankInfo is not null
                    ? BankModel.Create(
                        name: command.Payment.BankInfo.Name,
                        card: command.Payment.BankInfo.Card
                    )
                    : null
            )
        );
}
