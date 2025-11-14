using MediatR;
using Wallet.Organization.Domain.Enum.v1;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public class ForecastCommand : IRequest<ForecastResponse>
{
    public PeriodEnum Period { get; set; }
}
