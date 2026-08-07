using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Models.v1.Forecast;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Interfaces.v1.DataSource;

public interface IForecastDataSource
{
    Task<ForecastDataSetModel> GetForecastDataAsync(
        DateRange range,
        CancellationToken cancellationToken
    );
}
