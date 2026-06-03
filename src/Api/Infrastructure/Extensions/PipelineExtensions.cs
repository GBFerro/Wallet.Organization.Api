using MediatR;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class PipelineExtensions
{
    public static IServiceCollection AddPipelineBehaviors(
        this IServiceCollection services
    )
    {
        services.AddTransient(
            typeof(IPipelineBehavior<,>),
            typeof(ValidationBehavior<,>)
        );
        return services;
    }
}
