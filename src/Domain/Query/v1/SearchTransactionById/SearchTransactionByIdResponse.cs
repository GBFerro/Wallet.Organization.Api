using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public class SearchTransactionByIdResponse
{
    public static implicit operator SearchTransactionByIdResponse(Transaction entity)
    {
        if (entity is null)
        {
            return null;
        }

        return new SearchTransactionByIdResponse
        {
            Id = entity.Id,
            Description = entity.Description,
            Date = entity.Date,
            Type = entity.Type,
            Payment = new PaymentByIdResponse
            {
                Id = entity.Payment.Id,
                Amount = entity.Payment.Amount,
                Currency = entity.Payment.Currency,
                Method = entity.Payment.Method,
                Frequency = entity.Payment.Frequency,
                Installment = entity.Payment.Installment,
                BankInfo = new BankByIdResponse
                {
                    Id = entity.Payment.BankInfo.Id,
                    Name = entity.Payment.BankInfo.Name,
                    Card = entity.Payment.BankInfo.Card,
                },
            },
        };
    }

    public Guid Id { get; set; }

    public required string Description { get; set; }

    public DateOnly Date { get; set; }

    public TransactionEnum Type { get; set; }

    public required PaymentByIdResponse Payment { get; set; }

    public sealed record PaymentByIdResponse
    {
        public Guid Id { get; set; }

        public decimal Amount { get; set; }

        public required string Currency { get; set; }

        public RecurrenceEnum Frequency { get; set; }

        public int? Installment { get; set; }

        public PaymentMethodEnum Method { get; set; }

        public required BankByIdResponse BankInfo { get; set; }
    }

    public sealed record BankByIdResponse
    {
        public Guid Id { get; set; }

        public required string Name { get; set; }

        public CardEnum Card { get; set; }
    }
}
