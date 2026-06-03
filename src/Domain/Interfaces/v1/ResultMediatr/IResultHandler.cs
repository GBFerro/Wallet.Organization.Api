using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

public interface IResultHandler<TRequest, TResponse>
    : IRequestHandler<TRequest, Result<TResponse>>
    where TRequest : IResultRequest<TResponse> { }
