using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Tests.TransactionCommand.CreateTransaction;

public static class CreateTransactionCommandTest
{
    public static CreateTransactionCommand CreateValidCommand() =>
    new()
    {
        Description = "Test transaction",
        Date = new DateOnly(2025, 12, 12),
        Type = TransactionEnum.Expense,
        Payment = new()
        {
            Amount = 100,
            Currency = "USD",
            Method = PaymentMethodEnum.CreditCard,
            Frequency = FrequencyEnum.OneTime,
            Installment = 1,
            BankInfo = new()
            {
                Name = "Test Bank",
                Card = CardEnum.Physical
            }
        }
    };

    public static Transaction CreateTransactionEntity()
        => new()
        {
            Id = Guid.NewGuid(),
            Description = "Test transaction",
            Date = new DateOnly(2025, 12, 12),
            Type = TransactionEnum.Expense,
            Payment = new()
            {
                Id = Guid.NewGuid(),
                Amount = 100,
                Currency = "USD",
                Method = PaymentMethodEnum.CreditCard,
                Frequency = FrequencyEnum.OneTime,
                Installment = 1,
                BankInfo = new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Test Bank",
                    Card = CardEnum.Physical
                }
            }
        };

}
