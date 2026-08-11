using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public sealed class SearchTransactionByIdValidator
    : AbstractValidator<SearchTransactionByIdQuery>
{
    public SearchTransactionByIdValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithErrorCode(ErrorCatalog.TransactionIdRequired);
    }
}
