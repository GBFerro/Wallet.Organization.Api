using Microsoft.AspNetCore.Mvc;

namespace Wallet.Organization.Domain.Shared.v1;

public class BaseInput
{
    [FromRoute]
    public Guid Id { get; set; }
}
