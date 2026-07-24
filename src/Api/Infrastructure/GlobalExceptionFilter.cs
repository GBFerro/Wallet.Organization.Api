using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace Wallet.Organization.Api.Infrastructure;

public sealed class GlobalExceptionFilter(
    ILogger<GlobalExceptionFilter> logger,
    IHostEnvironment environment
) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        logger.LogError(
            context.Exception,
            "Unhandled exception processing {Method} {Path} (traceId: {TraceId})",
            context.HttpContext.Request.Method,
            context.HttpContext.Request.Path,
            context.HttpContext.TraceIdentifier
        );

        context.Result = new ObjectResult(
            new
            {
                code = "internal.server.error",
                message = "An unexpected error occurred.",
                traceId = context.HttpContext.TraceIdentifier,
                stackTrace = environment.IsDevelopment()
                    ? context.Exception.StackTrace
                    : null,
            }
        )
        {
            StatusCode = StatusCodes.Status500InternalServerError,
        };

        context.ExceptionHandled = true;
    }
}
