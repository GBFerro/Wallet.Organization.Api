using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Models.v1.AppSettings;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Infrastructure.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddAuthentication(
        this IServiceCollection services,
        IConfiguration builder
    )
    {
        var appSettings = builder.Get<AppSettings>();
        var errorCatalog = new ErrorMessageProvider("catalog.pt-br.json");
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
                    ValidIssuer = appSettings.JwtConfig.Issuer,
                    ValidAudience = appSettings.JwtConfig.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(
                            appSettings.JwtConfig.SecretKey
                        )
                    ),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.Zero,
                };

                opt.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";

                        return context.Response.WriteAsJsonAsync(
                            Result.Failure(
                                Error.Unauthorized(
                                    errorCatalog.GetMessage(
                                        ErrorCatalog.AuthUnauthorized
                                    )
                                )
                            )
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
        services.AddAuthorization(opt =>
        {
            opt.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            opt.AddPolicy(
                Policies.Admin,
                policy => policy.RequireRole(nameof(RoleEnum.Admin))
            );

            opt.AddPolicy(
                Policies.User,
                policy => policy.RequireRole(nameof(RoleEnum.User))
            );

            opt.AddPolicy(
                Policies.UserOrAdmin,
                policy =>
                    policy.RequireRole(nameof(RoleEnum.User), nameof(RoleEnum.Admin))
            );
        });
        return services;
    }
}
