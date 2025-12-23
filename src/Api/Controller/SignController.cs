using System.Net;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Domain.Command.v1.SignUp;

namespace Wallet.Organization.Api.Controller;

[Route("api/sign")]
[ApiController]
public class SignController : BaseController
{
    [HttpPost]
    [ProducesResponseType(
        typeof(SignUpResponse),
        (int)HttpStatusCode.Created
    )]
    public async Task<IActionResult> SignUp([FromBody] SignUpCommand input)
        => await SendAsync(input, HttpStatusCode.Created).ConfigureAwait(false);
}
