using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Query.v1.SearchTransactionById;

public class SearchTransactionByIdQuery : IResultRequest<SearchTransactionByIdResponse>
{
    public Guid Id { get; set; }

    public SearchTransactionByIdQuery(Guid id)
    {
        Id = id;
    }
}
