using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Interfaces.v1.Result;
public interface IResultHandler<in TRequest, TResponse> : IRequestHandler<TRequest, Result<TResponse>>
    where TRequest : IRequest<Result<TResponse>>
{
}
