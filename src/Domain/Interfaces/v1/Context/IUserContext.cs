namespace Wallet.Organization.Domain.Interfaces.v1.Context;

public interface IUserContext
{
    Guid? UserId { get; }
    string? Username { get; }
    Guid? SessionId { get; }
    string? Email { get; }
    string? TraceId { get; }
    bool IsAuthenticated { get; }

    Guid RequireUserId();
}
