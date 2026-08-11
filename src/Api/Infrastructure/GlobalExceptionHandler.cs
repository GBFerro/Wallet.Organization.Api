using Microsoft.AspNetCore.Diagnostics;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment,
    IErrorMessageProvider errorMessageProvider
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        logger.LogError(
            exception,
            "Unhandled exception processing {Method} {Path} (traceId: {TraceId})",
            httpContext.Request.Method,
            httpContext.Request.Path,
            httpContext.TraceIdentifier
        );

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/json";

        await httpContext.Response.WriteAsJsonAsync(
            new
            {
                code = ErrorCatalog.InternalServer,
                message = errorMessageProvider.GetMessage(ErrorCatalog.InternalServer),
                traceId = httpContext.TraceIdentifier,
                stackTrace = environment.IsDevelopment() ? exception.StackTrace : null,
            },
            cancellationToken
        );

        return true;
    }
}
