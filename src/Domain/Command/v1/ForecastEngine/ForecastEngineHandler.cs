using MediatR;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public class ForecastEngineHandler : IRequestHandler<ForecastEngineCommand, ForecastEngineResponse>
{
    private readonly DateOnly START_DATE = DateOnly.FromDateTime(DateTime.Now);
    private readonly IForecastDataSource _forecastDataSource;

    public ForecastEngineHandler(IForecastDataSource forecastDataSource)
    {
        _forecastDataSource = forecastDataSource;
    }

    public async Task<ForecastEngineResponse> Handle(ForecastEngineCommand request, CancellationToken cancellationToken)
    {
        var endDate = request.Period switch
        {
            PeriodEnum.ThisYear => new DateOnly(START_DATE.Year, 12, 31),
            PeriodEnum.Year => START_DATE.AddYears(1),
            PeriodEnum.ThisSemester => START_DATE.Month < 6 ? new DateOnly(START_DATE.Year, 6, 31) : new DateOnly(START_DATE.Year, 12, 31),
            PeriodEnum.Semester => START_DATE.AddMonths(6),
            //PeriodEnum.ThisQuarter => START_DATE.AddYears(1),
            PeriodEnum.Quarter => START_DATE.AddMonths(4),
            //PeriodEnum.ThisTrimester => START_DATE.AddMonths(2),
            PeriodEnum.Trimester => START_DATE.AddMonths(3),
            _ => START_DATE
        };

        var forecast = await _forecastDataSource.GetForecastData(START_DATE, endDate);

        return forecast;
    }
}
