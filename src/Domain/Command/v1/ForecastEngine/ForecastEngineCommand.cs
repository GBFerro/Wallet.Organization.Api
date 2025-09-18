using MediatR;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public class ForecastEngineCommand : IRequest<ForecastEngineResponse>
{
    public PeriodEnum Period { get; set; }
}
