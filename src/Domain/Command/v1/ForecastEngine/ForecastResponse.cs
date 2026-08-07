namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public sealed record ForecastResponse
{
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public decimal OpeningBalance { get; init; }
    public decimal ClosingBalance { get; init; }

    public IReadOnlyList<DailyProjectionResponse> Projections { get; init; } = [];
}
