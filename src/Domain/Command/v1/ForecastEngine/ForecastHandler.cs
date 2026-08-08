using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.ForecastEngine.Mapper;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Models.v1.Settings;
using Wallet.Organization.Domain.Services.v1.Forecast;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public sealed class ForecastHandler(
    IForecastDataSource forecastDataSource,
    TimeProvider timeProvider,
    AppSettings appSettings
) : IResultHandler<ForecastCommand, ForecastResponse>
{
    private const string DefaultBusinessTimeZoneId = "America/Sao_Paulo";

    public async Task<Result<ForecastResponse>> Handle(
        ForecastCommand request,
        CancellationToken cancellationToken
    )
    {
        var today = TodayInBusinessTimeZone();

        var range = ForecastWindow.For(today, request.Period);

        var data = await forecastDataSource.GetForecastDataAsync(
            range,
            cancellationToken
        );

        var forecast = ForecastCalculator.Calculate(range, data);

        return Result<ForecastResponse>.Success(ForecastMapper.ToResponse(forecast));
    }

    private DateOnly TodayInBusinessTimeZone()
    {
        var timeZoneId = string.IsNullOrWhiteSpace(appSettings.BusinessTimeZoneId)
            ? DefaultBusinessTimeZoneId
            : appSettings.BusinessTimeZoneId;

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), timeZone).DateTime
        );
    }
}
