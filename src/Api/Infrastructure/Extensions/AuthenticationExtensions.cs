using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1.Settings;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddAuthentication(
        this IServiceCollection services,
        AppSettings appSettings
    )
    {
        services
            .AddAuthentication(opt =>
            {
                opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                opt.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(opt =>
            {
                opt.SaveToken = true;
                opt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = appSettings!.JwtConfig!.Issuer,
                    ValidAudience = appSettings!.JwtConfig!.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(
                            appSettings!.JwtConfig!.SecretKey!
                        )
                    ),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidTypes = [TokenTypes.Access],
                };

                opt.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";

                        var errorCatalog =
                            context.HttpContext.RequestServices.GetRequiredService<IErrorMessageProvider>();

                        var result = Result.Failure(
                            Error.Unauthorized(
                                errorCatalog.GetMessage(ErrorCatalog.AuthUnauthorized)
                            )
                        );

                        return context.Response.WriteAsJsonAsync(
                            result,
                            context.HttpContext.RequestAborted
                        );
                    },
                };
            });

        return services;
    }

    public static IServiceCollection AddAuthorizationPolicy(
        this IServiceCollection services
    )
    {
        services
            .AddAuthorizationBuilder()
            .AddPolicy(Policies.Admin, policy => policy.RequireRole(nameof(Role.Admin)))
            .AddPolicy(Policies.User, policy => policy.RequireRole(nameof(Role.User)))
            .AddPolicy(
                Policies.UserOrAdmin,
                policy => policy.RequireRole(nameof(Role.User), nameof(Role.Admin))
            );
        return services;
    }
}
