using System.Net;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Command.v1.DeleteTransaction;
using Wallet.Organization.Domain.Command.v1.UpdateTransaction;
using Wallet.Organization.Domain.Query.v1.SearchTransaction;
using Wallet.Organization.Domain.Query.v1.SearchTransactionById;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Controller;

[Route("api/transactions")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class TransactionController(
    IMediator mediator,
    IErrorMessageProvider errorMessageProvider
) : BaseController(mediator, errorMessageProvider)
{
    [HttpPost]
    [ProducesResponseType(
        typeof(CreateTransactionResponse),
        (int)HttpStatusCode.Created
    )]
    public async Task<IActionResult> CreateTransaction(
        [FromBody] CreateTransactionCommand input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.Created, cancellationToken);

    [HttpGet]
    [ProducesResponseType(
        typeof(IEnumerable<SearchTransactionsResponse>),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SearchTransaction(
        [FromQuery] SearchTransactionsQuery input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.OK, cancellationToken);

    [HttpGet("{id}")]
    [ProducesResponseType(
        typeof(SearchTransactionByIdResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SearchTransactionById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken
    ) =>
        await SendResultAsync(
            new SearchTransactionByIdQuery(id),
            HttpStatusCode.OK,
            cancellationToken
        );

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(UpdateTransactionResponse), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> UpdateTransaction(
        [FromRoute] Guid id,
        [FromBody] UpdateTransactionCommand input,
        CancellationToken cancellationToken
    )
    {
        input.Id = id;
        return await SendResultAsync(input, HttpStatusCode.OK, cancellationToken);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(NoContent), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> DeleteTransaction(
        [FromRoute] DeleteTransactionCommand input,
        CancellationToken cancellationToken
    ) => await SendResultAsync(input, HttpStatusCode.Accepted, cancellationToken);
}
