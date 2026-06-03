using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Wallet.Organization.Domain.Shared.v1;

public class BaseInput<T, TResponse> : IRequest<TResponse>
    where T : class
    where TResponse : class
{
    [FromRoute]
    public Guid Id { get; set; }

    [FromBody]
    public T Body { get; set; }
}
