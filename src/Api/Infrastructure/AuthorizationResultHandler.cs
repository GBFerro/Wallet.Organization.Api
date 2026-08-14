using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Wallet.Organization.Api.Shared;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure;

public sealed class AuthorizationResultHandler(IErrorMessageProvider errorMessage)
    : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult
    )
    {
        if (authorizeResult.Forbidden)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";

            var response = new ApiResponse<object?>(
                null,
                [
                    new ErrorResponse(
                        ErrorCatalog.AuthForbidden,
                        errorMessage.GetMessage(ErrorCatalog.AuthForbidden)
                    ),
                ],
                []
            );

            await context.Response.WriteAsJsonAsync(response, context.RequestAborted);

            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
