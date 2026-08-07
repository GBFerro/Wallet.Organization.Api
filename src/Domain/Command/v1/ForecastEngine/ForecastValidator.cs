using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Services.v1.Forecast;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public sealed class ForecastValidator : AbstractValidator<ForecastCommand>
{
    public ForecastValidator()
    {
        RuleFor(command => command.Period)
            .Must(ForecastWindow.IsSupported)
            .WithErrorCode(ErrorCatalog.ForecastPeriodInvalid);
    }
}
