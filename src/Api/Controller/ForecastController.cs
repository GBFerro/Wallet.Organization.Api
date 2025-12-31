using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Controller;

[Route("api/forecast")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class ForecastController : BaseController
{
    public ForecastController(
        IMediator mediator,
        IErrorMessageProvider errorMessageProvider
    ) : base(mediator, errorMessageProvider)
    { }

    [HttpGet]
    [ProducesResponseType(
        typeof(ForecastResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> GetForecast([FromQuery] ForecastCommand input)
    {
        return await SendResultAsync(input, HttpStatusCode.OK);
    }
}
