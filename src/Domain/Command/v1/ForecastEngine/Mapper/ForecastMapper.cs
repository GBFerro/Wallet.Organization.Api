using Wallet.Organization.Domain.Models.v1.Forecast;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine.Mapper;

internal static class ForecastMapper
{
    public static ForecastResponse ToResponse(ForecastModel model) =>
        new()
        {
            StartDate = model.Range.Start,
            EndDate = model.Range.LastDay,
            OpeningBalance = model.OpeningBalance,
            ClosingBalance = model.ClosingBalance,
            Projections = [.. model.Projections.Select(ToResponse)],
        };

    private static DailyProjectionResponse ToResponse(
        DailyProjectionModel projection
    ) =>
        new()
        {
            Date = projection.Date,
            OpeningBalance = projection.OpeningBalance,
            Income = projection.Income,
            CreditCardExpenses = projection.CreditCardExpenses,
            CashEquivalentExpenses = projection.CashEquivalentExpenses,
            OtherExpenses = projection.OtherExpenses,
            TotalExpenses = projection.TotalExpenses,
            NetChange = projection.NetChange,
            ClosingBalance = projection.ClosingBalance,
        };
}
