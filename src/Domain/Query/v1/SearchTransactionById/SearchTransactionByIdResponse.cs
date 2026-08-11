using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public sealed record SearchTransactionByIdResponse
{
    public Guid Id { get; set; }

    public required string Description { get; set; }

    public DateOnly Date { get; set; }

    public TransactionType Type { get; set; }

    public required PaymentResponse? Payment { get; set; }

    public sealed record PaymentResponse
    {
        public Guid Id { get; set; }

        public decimal Amount { get; set; }

        public required string Currency { get; set; }

        public RecurrenceType Frequency { get; set; }

        public int? Installment { get; set; }

        public PaymentMethodType Method { get; set; }

        public required BankResponse? BankInfo { get; set; }
    }

    public sealed record BankResponse
    {
        public Guid Id { get; set; }

        public required string Name { get; set; }

        public CardType Card { get; set; }
    }

    public static SearchTransactionByIdResponse FromModel(TransactionModel model)
    {
        return new SearchTransactionByIdResponse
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
}
