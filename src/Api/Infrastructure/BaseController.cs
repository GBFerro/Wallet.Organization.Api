using System.Net;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Shared;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Api.Infrastructure;

[ApiController]
public class BaseController(
    IMediator mediator,
    IErrorMessageProvider errorMessageProvider
) : ControllerBase
{
    private readonly IMediator _mediator = mediator;
    private readonly IErrorMessageProvider _errorMessageProvider = errorMessageProvider;

    /// <summary>
    /// Sends a query/command through MediatR and returns the result directly
    /// The ResultActionFilter will automatically wrap it in Result pattern
    /// </summary>
    protected async Task<IActionResult> SendAsync<T>(
        IRequest<T> request,
        HttpStatusCode statusCode,
        CancellationToken cancellationToken
    )
    {
        return StatusCode(
            (int)statusCode,
            await _mediator.Send(request, cancellationToken)
        );
    }

    /// <summary>
    /// Sends a query/command and returns Ok() - useful for void operations
    /// </summary>
    protected async Task<IActionResult> SendCommandAsync<T>(
        IRequest<T> request,
        CancellationToken cancellationToken
    )
    {
        await _mediator.Send(request, cancellationToken);
        return Ok();
    }

    /// <summary>
    /// For operations that return Result<T>, this unwraps and handles errors automatically
    /// </summary>
    protected async Task<IActionResult> SendResultAsync<T>(
        IRequest<Result<T>> request,
        HttpStatusCode statusCode,
        CancellationToken cancellationToken
    )
    {
        var result = await _mediator.Send(request, cancellationToken);

        var translatedWarnings = result
            .Warnings.Select(warning => new WarningResponse(
                warning.Code,
                _errorMessageProvider.GetMessage(warning.Message)
            ))
            .ToList();

        var translatedErrors = result
            .Errors.Select(error => new ErrorResponse(
                error.Code,
                _errorMessageProvider.GetMessage(error.Message)
            ))
            .ToList();

        return result.Match(
            onSuccess: data =>
                StatusCode(
                    (int)statusCode,
                    new ApiResponse<T>(data, [], translatedWarnings)
                ),
            onFailure: errors =>
                StatusCode(
                    ToStatusCode(errors[0].Code),
                    new ApiResponse<T>(default, translatedErrors, translatedWarnings)
                )
        );
    }

    private static int ToStatusCode(string type) =>
        type switch
        {
            nameof(ErrorType.Validation) => StatusCodes.Status400BadRequest,
            nameof(ErrorType.Unauthorized) => StatusCodes.Status401Unauthorized,
            nameof(ErrorType.Forbidden) => StatusCodes.Status403Forbidden,
            nameof(ErrorType.NotFound) => StatusCodes.Status404NotFound,
            nameof(ErrorType.Conflict) => StatusCodes.Status409Conflict,
            nameof(ErrorType.Unprocessable) => StatusCodes.Status422UnprocessableEntity,
            nameof(ErrorType.NotImplemented) => StatusCodes.Status501NotImplemented,
            _ => StatusCodes.Status500InternalServerError,
        };
}
