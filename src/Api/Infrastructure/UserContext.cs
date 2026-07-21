using System.Security.Claims;
using Wallet.Organization.Domain.Interfaces.v1.Context;

public sealed class UserContext : IUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId =>
        Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

    public string? Email => User?.FindFirstValue(ClaimTypes.Email);

    public string Username => User?.FindFirstValue(ClaimTypes.Name);

    public Guid? SessionId =>
        Guid.TryParse(User?.FindFirstValue("sessionId"), out var sessionId)
            ? sessionId
            : null;
}
