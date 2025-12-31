using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.ForecastEngine;

public class ForecastCommand : IResultRequest<ForecastResponse>
{
    public PeriodEnum Period { get; set; }
}
