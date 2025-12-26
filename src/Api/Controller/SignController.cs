using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Domain.Command.v1.SignUp;

namespace Wallet.Organization.Api.Controller;

[Route("api/auth")]
[ApiController]
[AllowAnonymous]
public class SignController : BaseController
{
    [HttpPost("sign-up")]
    [ProducesResponseType(
        typeof(SignUpResponse),
        (int)HttpStatusCode.Created
    )]
    public async Task<IActionResult> SignUp([FromBody] SignUpCommand input)
        => await SendAsync(input, HttpStatusCode.Created);

    [HttpPost("sign-in")]
    [ProducesResponseType(
        typeof(SignInResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SignIn([FromBody] SignInCommand input)
        => await SendAsync(input, HttpStatusCode.OK);
}
