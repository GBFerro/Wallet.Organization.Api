using Microsoft.AspNetCore.Diagnostics;

namespace Wallet.Organization.Api.Infrastructure;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment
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
                code = "internal.server.error",
                message = "An unexpected error occurred.",
                traceId = httpContext.TraceIdentifier,
                stackTrace = environment.IsDevelopment() ? exception.StackTrace : null,
            },
            cancellationToken
        );

        return true;
    }
}
