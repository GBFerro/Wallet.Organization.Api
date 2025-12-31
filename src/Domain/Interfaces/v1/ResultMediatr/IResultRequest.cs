using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

public interface IResultRequest<TResponse> : IRequest<Result<TResponse>>
{
}
