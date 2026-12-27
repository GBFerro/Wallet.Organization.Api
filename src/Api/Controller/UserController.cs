using System.Net;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.CreateCard;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Controller;

[Route("api/users")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class UserController(
    IMediator mediator,
    IErrorMessageProvider errorMessageProvider
) : BaseController(mediator, errorMessageProvider)
{
    [HttpPost("card")]
    [ProducesResponseType(typeof(CreateCardResponse), (int)HttpStatusCode.Created)]
    public async Task<IActionResult> CreateCard(
        [FromBody] CreateCardCommand input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.Created, cancellationToken);
}
