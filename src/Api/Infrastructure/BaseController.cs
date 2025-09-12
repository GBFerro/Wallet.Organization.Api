using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Api.Infrastructure;

[ApiController]
[Route("api/[controller]")]
[ResultActionFilter]
public abstract class BaseController : ControllerBase
{
    private IMediator _mediator;
    protected IMediator Mediator => _mediator ??= HttpContext.RequestServices.GetService<IMediator>();

    /// <summary>
    /// Sends a query/command through MediatR and returns the result directly
    /// The ResultActionFilter will automatically wrap it in Result pattern
    /// </summary>
    protected async Task<IActionResult> SendAsync<T>(IRequest<T> request, HttpStatusCode statusCode)
    {
        return StatusCode((int)statusCode, await Mediator.Send(request));
    }

    /// <summary>
    /// Sends a query/command and returns Ok() - useful for void operations
    /// </summary>
    protected async Task<IActionResult> SendCommandAsync<T>(IRequest<T> request)
    {
        await Mediator.Send(request);
        return Ok();
    }

    /// <summary>
    /// For operations that return Result<T>, this unwraps and handles errors automatically
    /// </summary>
    protected async Task<IActionResult> SendResultAsync<T>(IRequest<Result<T>> request)
    {
        var result = await Mediator.Send(request);

        if (!result.IsSuccess)
        {
            var firstError = result.Errors.FirstOrDefault();
            return StatusCode((int)(firstError?.Code ?? HttpStatusCode.InternalServerError), result);
        }

        return Ok(result.Data);
    }
}
