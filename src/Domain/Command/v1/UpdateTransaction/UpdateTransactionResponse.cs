using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public sealed record UpdateTransactionResponse
{
    public Guid Id { get; init; }

    public required string Description { get; init; }

    public DateOnly Date { get; init; }

    public TransactionType Type { get; init; }

    public required PaymentResponse? Payment { get; init; }

    public sealed record PaymentResponse
    {
        public Guid Id { get; init; }

        public decimal Amount { get; init; }

        public required string Currency { get; init; }

        public RecurrenceType Frequency { get; init; }

        public int? Installment { get; init; }

        public PaymentMethodType Method { get; init; }

        public required BankResponse? BankInfo { get; init; }
    }

    public sealed record BankResponse
    {
        public Guid Id { get; init; }

        public required string Name { get; init; }

        public CardType Card { get; init; }
    }

    public static UpdateTransactionResponse FromModel(TransactionModel model) =>
        new()
        {
            Id = model.Id,
            Description = model.Description,
            Date = model.Date,
            Type = model.Type,
            Payment = model.Payment is null
                ? null
                : new PaymentResponse
                {
                    Id = model.Payment.Id,
                    Amount = model.Payment.Amount,
                    Currency = model.Payment.Currency,
                    Frequency = model.Payment.Frequency,
                    Installment = model.Payment.Installment,
                    Method = model.Payment.Method,
                    BankInfo = model.Payment.BankInfo is null
                        ? null
                        : new BankResponse
                        {
                            Id = model.Payment.BankInfo.Id,
                            Name = model.Payment.BankInfo.Name,
                            Card = model.Payment.BankInfo.Card,
                        },
                },
        };
}
