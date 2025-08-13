using Microsoft.AspNetCore.Mvc;

namespace Wallet.Organization.Api.Controller;

[Route("api/transactions")]
[ApiController]
public class TransactionController : ControllerBase
{
    public TransactionController()
    {
    }

    [HttpPost]
    public IActionResult CreateTransaction()
    {
        return Ok("Transaction created");
    }
}
