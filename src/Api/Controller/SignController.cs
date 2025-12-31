using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Domain.Command.v1.SignUp;

namespace Wallet.Organization.Api.Controller;

[Route("api/auth")]
[ApiController]
[AllowAnonymous]
public class SignController : BaseController
{
    public SignController(
        IMediator mediator,
        IErrorMessageProvider errorMessageProvider
    ) : base(mediator, errorMessageProvider)
    { }

    [HttpPost("sign-up")]
    [ProducesResponseType(
        typeof(SignUpResponse),
        (int)HttpStatusCode.Created
    )]
    public async Task<IActionResult> SignUp([FromBody] SignUpCommand input)
        => await SendResultAsync(input, HttpStatusCode.Created);

    [HttpPost("sign-in")]
    [ProducesResponseType(
        typeof(SignInResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SignIn([FromBody] SignInCommand input)
        => await SendResultAsync(input, HttpStatusCode.OK);
}
