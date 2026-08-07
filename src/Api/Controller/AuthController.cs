using System.Net;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.RefreshToken;
using Wallet.Organization.Domain.Command.v1.SignIn;
using Wallet.Organization.Domain.Command.v1.SignUp;

namespace Wallet.Organization.Api.Controller;

[Route("api/auth")]
[ApiController]
[AllowAnonymous]
public class AuthController : BaseController
{
    public AuthController(
        IMediator mediator,
        IErrorMessageProvider errorMessageProvider
    )
        : base(mediator, errorMessageProvider) { }

    [HttpPost("sign-up")]
    [ProducesResponseType(typeof(SignUpResponse), (int)HttpStatusCode.Created)]
    public async Task<IActionResult> SignUp(
        [FromBody] SignUpCommand input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.Created, cancellationToken);

    [HttpPost("sign-in")]
    [ProducesResponseType(typeof(SignInResponse), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> SignIn(
        [FromBody] SignInCommand input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.OK, cancellationToken);

    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(RefreshTokenResponse), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenCommand input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.OK, cancellationToken);
}
