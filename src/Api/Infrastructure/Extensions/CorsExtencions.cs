namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class CorsExtensions
{
    public static IServiceCollection AddApiCors(this IServiceCollection services)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("Origins", cors =>
            {
                cors.WithOrigins("https://localhost:50001")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        return services;
    }
}