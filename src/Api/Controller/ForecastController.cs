using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Controller;

[Route("api/forecast")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class ForecastController : BaseController
{
    [HttpGet]
    [ProducesResponseType(
        typeof(ForecastResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> GetForecast([FromQuery] ForecastCommand input)
    {
        return await SendAsync(input, HttpStatusCode.OK);
    }
}
