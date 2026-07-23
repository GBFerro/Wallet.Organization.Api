using Microsoft.AspNetCore.Mvc;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class ControllerExtensions
{
    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressInferBindingSourcesForParameters = true;
        });

        services.AddControllers(options =>
        {
            options.Filters.Add<GlobalExceptionFilter>();
        });

        return services;
    }
}
