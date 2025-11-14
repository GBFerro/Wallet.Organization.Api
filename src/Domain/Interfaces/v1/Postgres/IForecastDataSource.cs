using Wallet.Organization.Domain.Command.v1.ForecastEngine;

namespace Wallet.Organization.Domain.Interfaces.v1.Postgres;

public interface IForecastDataSource
{
    Task<ForecastResponse> GetForecastData(DateOnly startDate, DateOnly endDate);
}
