using System.Net;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Api.Shared;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Controller;

[Route("api/forecast")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class ForecastController(
    IMediator mediator,
    IErrorMessageProvider errorMessageProvider
) : BaseController(mediator, errorMessageProvider)
{
    [HttpGet]
    [ProducesResponseType(typeof(ForecastResponse), (int)HttpStatusCode.OK)]
    [ProducesResponseType(
        typeof(ApiResponse<ForecastResponse>),
        (int)HttpStatusCode.BadRequest
    )]
    public async Task<IActionResult> GetForecast(
        [FromQuery] ForecastCommand input,
        CancellationToken cancellationToken
    )
    {
        return await SendResultAsync(input, HttpStatusCode.OK, cancellationToken);
    }
}
