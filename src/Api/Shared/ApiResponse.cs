using System.Text.Json.Serialization;

namespace Wallet.Organization.Api.Shared;

public sealed record ApiResponse<T>(
    T? Data,
    IReadOnlyList<ErrorResponse> Errors,
    IReadOnlyList<WarningResponse> Warnings
)
{
    [JsonPropertyOrder(-1)]
    public bool IsSuccess => Errors.Count == 0;
}
