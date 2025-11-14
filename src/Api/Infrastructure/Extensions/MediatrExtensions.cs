using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Infrastructure.Data.Query.Query.v1.SearchTransaction;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class MediatRExtensions
{
    public static IServiceCollection AddMediatRHandlers(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblies(
                typeof(CreateTransactionHandler).Assembly,
                typeof(SearchTransactionHandler).Assembly
            );
        });

        return services;
    }
}