using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Query.v1.SearchTransaction;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class MediatRExtensions
{
    public static IServiceCollection AddMediatRHandlers(
        this IServiceCollection services
    )
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblies(
                typeof(CreateTransactionHandler).Assembly,
                typeof(SearchTransactionsHandler).Assembly
            );
        });

        return services;
    }
}
