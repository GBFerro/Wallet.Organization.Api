namespace Wallet.Organization.Domain.Interfaces.v1.Controller;

public interface IMediatr<TRequest>
{
    Task<TResponse> Send<TResponse>(TRequest request, CancellationToken cancellationToken = default);
}
