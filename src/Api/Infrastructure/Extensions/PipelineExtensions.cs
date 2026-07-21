using FluentValidation;
using MediatR;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;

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

        var validatorInterface = typeof(IValidator<>);
        var domainAssembly = typeof(CreateTransactionValidator).Assembly;

        foreach (var type in domainAssembly.GetTypes())
        {
            var closedValidatorInterfaces = type.GetInterfaces()
                .Where(i =>
                    i.IsGenericType
                    && i.GetGenericTypeDefinition() == validatorInterface
                )
                .ToList();

            foreach (var vi in closedValidatorInterfaces)
            {
                services.AddTransient(vi, type);
            }
        }

        return services;
    }
}
