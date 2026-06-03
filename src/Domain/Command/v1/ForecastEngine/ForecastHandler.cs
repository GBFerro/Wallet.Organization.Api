using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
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
        var endDate = request.Period switch
        {
            PeriodEnum.ThisYear => new DateOnly(START_DATE.Year, 12, 31),
            PeriodEnum.Year => START_DATE.AddYears(1),
            PeriodEnum.ThisSemester => START_DATE.Month < 6
                ? new DateOnly(START_DATE.Year, 6, 30)
                : new DateOnly(START_DATE.Year, 12, 31),
            PeriodEnum.Semester => START_DATE.AddMonths(6),
            PeriodEnum.ThisQuarter => START_DATE.Month < 4
                ? new DateOnly(START_DATE.Year, 4, 30)
            : START_DATE.Month < 8 ? new DateOnly(START_DATE.Year, 8, 31)
            : new DateOnly(START_DATE.Year, 12, 31),
            PeriodEnum.Quarter => START_DATE.AddMonths(4),
            PeriodEnum.ThisTrimester => START_DATE.Month < 3
                ? new DateOnly(START_DATE.Year, 3, 31)
            : START_DATE.Month < 6 ? new DateOnly(START_DATE.Year, 6, 30)
            : START_DATE.Month < 9 ? new DateOnly(START_DATE.Year, 9, 30)
            : new DateOnly(START_DATE.Year, 12, 31),
            PeriodEnum.Trimester => START_DATE.AddMonths(3),
            _ => START_DATE,
        };

        var forecast = await _forecastDataSource.GetForecastDataAsync(
            START_DATE,
            endDate
        );

        return forecast;
    }
}
