using System.Net;
using MediatR;
using Microsoft.AspNetCore.Authorization;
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
public class TransactionController : BaseController
{
    public TransactionController(
        IMediator mediator,
        IErrorMessageProvider errorMessageProvider
    )
        : base(mediator, errorMessageProvider) { }

    [HttpPost]
    [ProducesResponseType(
        typeof(CreateTransactionResponse),
        (int)HttpStatusCode.Created
    )]
    public async Task<IActionResult> CreateTransaction(
        [FromBody] CreateTransactionCommand input
    ) => await SendResultAsync(input, HttpStatusCode.Created);

    [HttpGet]
    [ProducesResponseType(
        typeof(IEnumerable<SearchTransactionsResponse>),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SearchTransaction(
        [FromQuery] SearchTransactionsQuery input
    ) => await SendResultAsync(input, HttpStatusCode.OK);

    [HttpGet("{id}")]
    [ProducesResponseType(
        typeof(SearchTransactionByIdResponse),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SearchTransactionById([FromRoute] Guid id) =>
        await SendResultAsync(new SearchTransactionByIdQuery(id), HttpStatusCode.OK);

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(Unit), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> UpdateTransaction(
        [FromRoute] Guid id,
        [FromBody] UpdateTransactionCommand input
    )
    {
        input.Id = id;
        return await SendResultAsync(input, HttpStatusCode.Accepted);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(Unit), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> DeleteTransaction(
        [FromRoute] DeleteTransactionCommand input
    ) => await SendResultAsync(input, HttpStatusCode.Accepted);
}
