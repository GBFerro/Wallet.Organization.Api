namespace Wallet.Organization.Domain.Interfaces.v1.Context;
public interface IUserContext
{
    string? UserId { get; }
    string? Username { get; }
    string? SessionId { get; }
    string? Email { get; }
}
