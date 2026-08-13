using System.Runtime.InteropServices;

namespace Wallet.Organization.Domain.Shared.v1.ValueObjects;

[StructLayout(LayoutKind.Auto)]
public readonly record struct RefreshTokenPrincipal(string Email, Guid SessionId);
