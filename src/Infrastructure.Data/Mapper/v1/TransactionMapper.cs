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

    public static TransactionModel ToDomain(Transaction entity) =>
        TransactionModel.Restore(
            entity.Id,
            entity.Type,
            entity.UserId,
            entity.Description,
            entity.Date,
            entity.Payment is null ? null : ToPaymentDomain(entity.Payment)
        );

    public static void Apply(TransactionModel model, Transaction entity)
    {
        entity.Type = model.Type;
        entity.Description = model.Description;
        entity.Date = model.Date;

        if (model.Payment is null)
        {
            entity.Payment = null;
            entity.PaymentId = null;
            return;
        }

        if (entity.Payment is null || !entity.Payment.Id.Equals(model.Payment.Id))
        {
            entity.Payment = ToPaymentEntity(model.Payment);
            entity.PaymentId = model.Payment.Id;
            return;
        }

        ApplyPayment(model.Payment, entity.Payment);
    }

    private static void ApplyPayment(PaymentModel model, Payment entity)
    {
        entity.Amount = model.Amount;
        entity.Frequency = model.Frequency;
        entity.Method = model.Method;
        entity.Currency = model.Currency;
        entity.Installment = model.Installment;

        if (model.BankInfo is null)
        {
            entity.BankInfo = null;
            return;
        }

        if (entity.BankInfo is null || !entity.BankInfo.Id.Equals(model.BankInfo.Id))
        {
            entity.BankInfo = ToBankEntity(model.BankInfo, entity.Id);
            return;
        }

        entity.BankInfo.Name = model.BankInfo.Name;
        entity.BankInfo.Card = model.BankInfo.Card;
    }

    private static Payment ToPaymentEntity(PaymentModel model) =>
        new()
        {
            Id = model.Id,
            Amount = model.Amount,
            Frequency = model.Frequency,
            Method = model.Method,
            Currency = model.Currency,
            Installment = model.Installment,
            BankInfo = model.BankInfo is null
                ? null
                : ToBankEntity(model.BankInfo, model.Id),
        };

    private static PaymentModel ToPaymentDomain(Payment entity) =>
        PaymentModel.Restore(
            entity.Id,
            entity.Amount,
            entity.Frequency,
            entity.Method,
            entity.Currency,
            entity.Installment,
            entity.BankInfo is null ? null : ToBankDomain(entity.BankInfo)
        );

    private static Bank ToBankEntity(BankModel model, Guid paymentId) =>
        new()
        {
            Id = model.Id,
            PaymentId = paymentId,
            Name = model.Name,
            Card = model.Card,
        };

    private static BankModel ToBankDomain(Bank entity) =>
        BankModel.Restore(entity.Id, entity.Name, entity.Card);
}
