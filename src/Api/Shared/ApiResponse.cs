namespace Wallet.Organization.Api.Shared;

public sealed record ApiResponse<T>(
    T? Data,
    IReadOnlyList<ErrorResponse> Errors,
    IReadOnlyList<WarningResponse> Warnings
);

public sealed record ErrorResponse(string Code, string Message);

public sealed record WarningResponse(string Code, string Message);
