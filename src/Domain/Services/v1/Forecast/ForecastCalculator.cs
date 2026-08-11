using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Domain.Models.v1.Forecast;
using Wallet.Organization.Domain.Shared.v1.ValueObjects;

namespace Wallet.Organization.Domain.Services.v1.Forecast;

public static class ForecastCalculator
{
    public static ForecastModel Calculate(DateRange range, ForecastDataSetModel data)
    {
        var occurrences = data
            .RecurringTemplates.SelectMany(template =>
                Expand(template, range.EndExclusive)
            )
            .ToList();

        var openingBalance =
            data.OneOffBalanceBeforeWindow
            + occurrences
                .Where(entry => entry.Date < range.Start)
                .Sum(entry => entry.SignedAmount);

        var entriesByDate = data
            .OneOffTransactionsInWindow.Select(transaction =>
                ProjectedEntryModel.From(transaction, transaction.Date)
            )
            .Concat(occurrences.Where(entry => range.Contains(entry.Date)))
            .GroupBy(entry => entry.Date)
            .ToDictionary(group => group.Key, group => group.ToList());

        var projections = new List<DailyProjectionModel>(range.TotalDays);
        var balance = openingBalance;

        foreach (var day in range.Days())
        {
            var entries = entriesByDate.TryGetValue(day, out var ofTheDay)
                ? ofTheDay
                : (IEnumerable<ProjectedEntryModel>)[];

            var projection = DailyProjectionModel.Create(day, balance, entries);
            balance = projection.ClosingBalance;
            projections.Add(projection);
        }

        return ForecastModel.Create(range, openingBalance, projections);
    }

    private static IEnumerable<ProjectedEntryModel> Expand(
        TransactionModel template,
        DateOnly untilExclusive
    )
    {
        var payment =
            template.Payment
            ?? throw new InvalidOperationException(
                ErrorCatalog.ForecastPaymentNotLoaded
            )
            {
                Data = { ["transactionId"] = template.Id },
            };

        return RecurrenceExpander
            .Occurrences(
                template.Date,
                payment.Frequency,
                payment.Installment,
                untilExclusive
            )
            .Select(date => ProjectedEntryModel.From(template, date));
    }
}
