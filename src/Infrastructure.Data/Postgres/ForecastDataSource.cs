using Microsoft.EntityFrameworkCore;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1.Forecast;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Mapper.v1;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public sealed class ForecastDataSource(AppDbContext appContext) : IForecastDataSource
{
    public Task<ForecastDataSetModel> GetForecastDataAsync(
        DateRange range,
        CancellationToken cancellationToken
    ) => GetForecastDataInternalAsync(range, cancellationToken);

    private async Task<ForecastDataSetModel> GetForecastDataInternalAsync(
        DateRange range,
        CancellationToken cancellationToken
    )
    {
        var oneOffBalanceBefore = await appContext
            .Transactions.Where(t =>
                t.Payment!.Frequency == RecurrenceType.OneTime && t.Date < range.Start
            )
            .SumAsync(
                t =>
                    t.Type == TransactionType.Income
                        ? t.Payment!.Amount
                        : -t.Payment!.Amount,
                cancellationToken
            );

        var oneOffInWindow = await appContext
            .Transactions.AsNoTracking()
            .Where(t =>
                t.Payment!.Frequency == RecurrenceType.OneTime
                && t.Date >= range.Start
                && t.Date < range.EndExclusive
            )
            .Include(t => t.Payment)
            .OrderBy(t => t.Date)
            .ToListAsync(cancellationToken);

        var recurringTemplates = await appContext
            .Transactions.AsNoTracking()
            .Where(t =>
                t.Payment!.Frequency != RecurrenceType.OneTime
                && t.Date < range.EndExclusive
            )
            .Include(t => t.Payment)
            .ToListAsync(cancellationToken);

        return new ForecastDataSetModel(
            oneOffBalanceBefore,
            [.. oneOffInWindow.Select(TransactionMapper.ToDomain)],
            [.. recurringTemplates.Select(TransactionMapper.ToDomain)]
        );
    }
}
