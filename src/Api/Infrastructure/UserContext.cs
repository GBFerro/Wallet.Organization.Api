using System.Security.Claims;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Shared.v1.Constants;

namespace Wallet.Organization.Api.Infrastructure;

public sealed class UserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UserId =>
        Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

    public string? Email => User?.FindFirstValue(ClaimTypes.Email);

    public string? Username => User?.FindFirstValue(ClaimTypes.Name);

    public Guid? SessionId =>
        Guid.TryParse(
            User?.FindFirstValue(CustomClaimTypes.SessionId),
            out var sessionId
        )
            ? sessionId
            : null;

    public string? TraceId => httpContextAccessor.HttpContext?.TraceIdentifier;

    public bool IsAuthenticated =>
        httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    public Guid RequireUserId() =>
        UserId
        ?? throw new InvalidOperationException(
            "UserId não encontrado ou inválido no token do usuário autenticado."
        );
}
