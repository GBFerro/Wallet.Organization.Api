using System.Net;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Api.Infrastructure;

[ApiController]
public class BaseController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IErrorMessageProvider _errorMessageProvider;

    public BaseController(
        IMediator mediator,
        IErrorMessageProvider errorMessageProvider
    )
    {
        _mediator = mediator;
        _errorMessageProvider = errorMessageProvider;
    }

    /// <summary>
    /// Sends a query/command through MediatR and returns the result directly
    /// The ResultActionFilter will automatically wrap it in Result pattern
    /// </summary>
    protected async Task<IActionResult> SendAsync<T>(
        IRequest<T> request,
        HttpStatusCode statusCode
    )
    {
        return StatusCode((int)statusCode, await _mediator.Send(request));
    }

    /// <summary>
    /// Sends a query/command and returns Ok() - useful for void operations
    /// </summary>
    protected async Task<IActionResult> SendCommandAsync<T>(IRequest<T> request)
    {
        await _mediator.Send(request);
        return Ok();
    }

    /// <summary>
    /// For operations that return Result<T>, this unwraps and handles errors automatically
    /// </summary>
    protected async Task<IActionResult> SendResultAsync<T>(
        IRequest<Result<T>> request,
        HttpStatusCode statusCode
    )
    {
        var result = await _mediator.Send(request);

        result.Warnings =
        [
            .. result.Warnings.Select(warning => new Warning(
                warning.Code,
                _errorMessageProvider.GetMessage(warning.Message)
            )),
        ];
        if (!result.IsSuccess)
        {
            var firstError = result.Errors.FirstOrDefault();
            result.Errors =
            [
                .. result.Errors.Select(error => new Error(
                    error.Code,
                    _errorMessageProvider.GetMessage(error.Message)
                )),
            ];
            return StatusCode((int)firstError.Code, result);
        }

        return StatusCode((int)statusCode, result);
    }

    private static int ToStatusCode(ErrorType type) =>
        type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unprocessable => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError,
        };
}
