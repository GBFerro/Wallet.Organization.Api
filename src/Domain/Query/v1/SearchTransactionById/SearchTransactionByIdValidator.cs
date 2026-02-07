using FluentValidation;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;
public class SearchTransactionByIdValidator : AbstractValidator<SearchTransactionByIdQuery>
{
    public SearchTransactionByIdValidator()
    {
    }
}
