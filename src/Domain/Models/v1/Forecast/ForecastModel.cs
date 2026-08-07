using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Models.v1.Forecast;

public sealed class ForecastModel
{
    private ForecastModel(
        DateRange range,
        decimal openingBalance,
        IReadOnlyList<DailyProjectionModel> projections
    )
    {
        Range = range;
        OpeningBalance = openingBalance;
        Projections = projections;
    }

    public DateRange Range { get; }
    public decimal OpeningBalance { get; }
    public IReadOnlyList<DailyProjectionModel> Projections { get; }
    public decimal ClosingBalance => Projections[^1].ClosingBalance;

    public static ForecastModel Create(
        DateRange range,
        decimal openingBalance,
        IReadOnlyList<DailyProjectionModel> projections
    )
    {
        if (projections.Count != range.TotalDays)
        {
            throw new ArgumentException(
                $"Esperadas {range.TotalDays} projeções, recebidas {projections.Count}.",
                nameof(projections)
            );
        }

        return new ForecastModel(range, openingBalance, projections);
    }
}
