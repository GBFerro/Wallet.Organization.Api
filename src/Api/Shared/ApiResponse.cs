namespace Wallet.Organization.Api.Shared;

public sealed record ApiResponse<T>(
    T? Data,
    IReadOnlyList<ErrorResponse> Errors,
    IReadOnlyList<WarningResponse> Warnings
);
