using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public class ForecastHandler : IResultHandler<ForecastCommand, ForecastResponse>
{
    private readonly DateTime TODAY = DateTime.UtcNow;
    private readonly DateTime _today;
    private readonly DateOnly START_DATE;
    private readonly IForecastDataSource _forecastDataSource;

    public ForecastHandler(IForecastDataSource forecastDataSource)
    {
        _forecastDataSource = forecastDataSource;
        _today = DateTime.UtcNow;
        START_DATE = new DateOnly(_today.Year, _today.Month, 1);
    }

    public async Task<Result<ForecastResponse>> Handle(
        ForecastCommand request,
        CancellationToken cancellationToken
    )
    {
        var endDate = ForecastDateRange.ResolveEndDate(START_DATE, request.Period);

        var forecast = await _forecastDataSource.GetForecastDataAsync(
            START_DATE,
            endDate
        );

        // if (forecast is null)
        // {
        //     return Result.Failure(
        //         new List<Error>
        //         {
        //             Error.Custom(
        //                 System.Net.HttpStatusCode.InternalServerError,
        //                 ErrorCatalog.ForecastDataSourceError
        //             ),
        //         }
        //     );
        // }

        return Result<ForecastResponse>.Success(forecast);
    }
}
