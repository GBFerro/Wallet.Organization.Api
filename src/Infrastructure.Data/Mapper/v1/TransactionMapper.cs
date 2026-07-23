using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Entities;

namespace Wallet.Organization.Infrastructure.Data.Mapper.v1;

public static class TransactionMapper
{
    public static Transaction ToEntity(TransactionModel transaction) =>
        new()
        {
            Id = transaction.Id,
            Type = transaction.Type,
            UserId = transaction.UserId,
            Description = transaction.Description,
            Date = transaction.Date,
            PaymentId = transaction.Payment?.Id,
            Payment = transaction.Payment is null
                ? null
                : ToPaymentEntity(transaction.Payment),
        };

    public static TransactionModel ToDomain(Transaction e) =>
        TransactionModel.Restore(
            e.Id,
            e.Type,
            e.UserId,
            e.Description,
            e.Date,
            e.Payment is null ? null : ToPaymentDomain(e.Payment)
        );

    private static Payment ToPaymentEntity(PaymentModel m) =>
        new()
        {
            Id = m.Id,
            Amount = m.Amount,
            Frequency = m.Frequency,
            Method = m.Method,
            Currency = m.Currency,
            Installment = m.Installment,
            BankInfo = m.BankInfo is null ? null : ToBankEntity(m.BankInfo, m.Id),
        };

    private static PaymentModel ToPaymentDomain(Payment e) =>
        PaymentModel.Restore(
            e.Id,
            e.Amount,
            e.Frequency,
            e.Method,
            e.Currency,
            e.Installment,
            e.BankInfo is null ? null : ToBankDomain(e.BankInfo)
        );

    private static Bank ToBankEntity(BankModel m, Guid paymentId) =>
        new()
        {
            Id = m.Id,
            PaymentId = paymentId,
            Name = m.Name,
            Card = m.Card,
        };

    private static BankModel ToBankDomain(Bank e) =>
        BankModel.Restore(e.Id, e.Name, e.Card);
}
