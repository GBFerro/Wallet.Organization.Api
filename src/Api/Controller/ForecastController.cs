using Microsoft.AspNetCore.Mvc;
using System.Net;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;

namespace Wallet.Organization.Api.Controller;

[Route("api/forecast")]
[ApiController]
public class ForecastController : BaseController
{
    [HttpGet]
    [ProducesResponseType(
        typeof(ForecastEngineResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SearchTransaction([FromQuery] ForecastEngineCommand input)
    {
        return await SendAsync(input, HttpStatusCode.OK);
    }
}
