using Wallet.Organization.Domain.Command.v1.CreateTransaction;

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
                typeof(CreateTransactionHandler).Assembly
            );
        });

        return services;
    }
}
