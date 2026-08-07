using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Extensions;

public static class PaymentMethodTypeExtensions
{
    public static ExpenseBucket ToExpenseBucket(this PaymentMethodType method) =>
        method switch
        {
            PaymentMethodType.CreditCard => ExpenseBucket.CreditCard,
            PaymentMethodType.DebitCard
            or PaymentMethodType.Pix
            or PaymentMethodType.Cash => ExpenseBucket.CashEquivalent,
            _ => ExpenseBucket.Other,
        };
}
