using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public class SearchTransactionByIdQuery(Guid id)
    : IResultRequest<SearchTransactionByIdResponse>
{
    public Guid Id { get; set; } = id;
}
