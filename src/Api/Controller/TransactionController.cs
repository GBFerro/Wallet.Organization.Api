using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using Wallet.Organization.Api.Infrastructure;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Command.v1.DeleteTransaction;
using Wallet.Organization.Domain.Command.v1.UpdateTransaction;
using Wallet.Organization.Domain.Shared.v1.Constants;
using Wallet.Organization.Infrastructure.Data.Query.Query.v1.SearchTransaction;

namespace Wallet.Organization.Api.Controller;

[Route("api/transactions")]
[ApiController]
[Authorize(Policy = Policies.UserOrAdmin)]
public class TransactionController : BaseController
{
    [HttpPost]
    [ProducesResponseType(
        typeof(CreateTransactionResponse),
        (int)HttpStatusCode.Created
    )]
    public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionCommand input) =>
        await SendAsync(input, HttpStatusCode.Created);

    [HttpGet]
    [ProducesResponseType(
        typeof(IEnumerable<SearchTransactionResponse>),
        (int)HttpStatusCode.OK
    )]
    public async Task<IActionResult> SearchTransaction() =>
        await SendAsync(new SearchTransactionQuery(), HttpStatusCode.OK);

    [HttpPut("{id}")]
    [ProducesResponseType(
        typeof(Unit),
        (int)HttpStatusCode.Accepted
    )]
    public async Task<IActionResult> UpdateTransaction([FromRoute] Guid id, [FromBody] UpdateTransactionCommand input)
    {
        input.Id = id;
        return await SendAsync(input, HttpStatusCode.Accepted);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(
        typeof(Unit),
        (int)HttpStatusCode.Accepted
    )]
    public async Task<IActionResult> DeleteTransaction([FromRoute] DeleteTransactionCommand input) =>
        await SendAsync(input, HttpStatusCode.Accepted);
}
