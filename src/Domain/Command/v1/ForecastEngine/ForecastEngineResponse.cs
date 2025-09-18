namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public sealed partial class ForecastEngineResponse
{
    public DateOnly StartDate { get; set; }

    public IEnumerable<Projection> Projections { get; set; }

    public class Projection
    {
        public DateOnly Date { get; set; }

        public decimal Net { get; set; }

        public decimal Income { get; set; }

        public decimal CardExpenses { get; set; }

        public decimal DebitExpenses { get; set; }

        public decimal OtherExpenses { get; set; }

        public decimal TotalExpenses { get; set; }

        public decimal CurrentAmount { get; set; }
    }
}
