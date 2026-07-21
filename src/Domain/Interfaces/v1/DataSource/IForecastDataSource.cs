using Wallet.Organization.Domain.Command.v1.ForecastEngine;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IForecastDataSource
{
    Task<ForecastResponse> GetForecastDataAsync(DateOnly startDate, DateOnly endDate);
}
