using Bogus;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Builders;

/// <summary>
/// Fakers centralizados (Bogus) para gerar dados de teste realistas.
/// OBS: os inicializadores abaixo assumem que CreateTransactionCommand e seus
/// sub-objetos são records/classes com init/set. Se forem posicionais,
/// troque para RuleFor + CustomInstantiator.
/// </summary>
public static class TransactionFakers
{
    public static Faker<CreateTransactionCommand> Command(bool withBankInfo = true) =>
        new Faker<CreateTransactionCommand>("pt_BR").CustomInstantiator(
            f => new CreateTransactionCommand
            {
                Type = Enum.TryParse<TransactionType>(
                    f.PickRandom("Expense", "Income"),
                    out var type
                )
                    ? type
                    : TransactionType.Expense,
                Description = f.Commerce.ProductDescription(),
                Date = DateOnly.FromDateTime(f.Date.RecentOffset(30).UtcDateTime),
                Payment = new CreateTransactionCommand.PaymentCommand
                {
                    Amount = f.Finance.Amount(1, 5_000),
                    Frequency = Enum.TryParse<RecurrenceType>(
                        f.PickRandom("Once", "Monthly"),
                        out var frequency
                    )
                        ? frequency
                        : RecurrenceType.OneTime,
                    Installment = f.Random.Int(1, 12),
                    Currency = "BRL",
                    Method = Enum.TryParse<PaymentMethodType>(
                        f.PickRandom("CreditCard", "Pix", "Debit"),
                        out var method
                    )
                        ? method
                        : PaymentMethodType.CreditCard,
                    BankInfo = withBankInfo
                        ? new CreateTransactionCommand.BankCommand
                        {
                            Name = f.Company.CompanyName(),
                            Card = Enum.TryParse<CardType>(
                                f.PickRandom("Physical", "Virtual", "Debit"),
                                out var card
                            )
                                ? card
                                : CardType.Physical,
                        }
                        : null,
                },
            }
        );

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
