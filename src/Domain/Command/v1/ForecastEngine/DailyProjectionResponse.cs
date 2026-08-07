namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public sealed record DailyProjectionResponse
{
    public DateOnly Date { get; init; }
    public decimal OpeningBalance { get; init; }
    public decimal Income { get; init; }
    public decimal CreditCardExpenses { get; init; }
    public decimal CashEquivalentExpenses { get; init; }
    public decimal OtherExpenses { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal NetChange { get; init; }
    public decimal ClosingBalance { get; init; }
}
