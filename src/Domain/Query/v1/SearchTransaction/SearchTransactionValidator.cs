using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Query.v1.SearchTransaction;

public sealed class SearchTransactionValidator
    : AbstractValidator<SearchTransactionsQuery>
{
    public SearchTransactionValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum()
            .WithErrorCode(ErrorCatalog.TransactionTypeInvalid);

        RuleFor(x => x.PaymentType)
            .IsInEnum()
            .WithErrorCode(ErrorCatalog.PaymentMethodInvalid);
    }
}
