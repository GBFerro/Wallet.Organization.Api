using System.Security.Claims;
using Wallet.Organization.Domain.Interfaces.v1.Context;

public sealed class UserContext : IUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User =>
        _httpContextAccessor.HttpContext?.User;

    public string? UserId =>
        User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? Email =>
        User?.FindFirstValue(ClaimTypes.Email);

    public string Username =>
        User?.FindFirstValue(ClaimTypes.Name);

    public string SessionId =>
        User?.FindFirstValue("sessionId");
}
