using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Entities;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Models.v1;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Infrastructure.Data.Shared;
using static Wallet.Organization.Domain.Command.v1.ForecastEngine.ForecastResponse;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public sealed class ForecastDataSource : DataSourceBase, IForecastDataSource
{
    private readonly AppDbContext _context;

    public ForecastDataSource(AppDbContext appContext)
        : base()
    {
        _context = appContext;
    }

    public async Task<ForecastResponse> GetForecastDataAsync(
        DateOnly startDate,
        DateOnly endDate
    )
    {
        return await ExecuteAsync(async () =>
            await GetForecastDataInternal(startDate, endDate)
        );
    }

    private async Task<ForecastResponse> GetForecastDataInternal(
        DateOnly startDate,
        DateOnly endDate
    )
    {
        var warnings = new List<Warning>();
        var transactions = _context
            .Transactions.Where(t => t.Date >= startDate && t.Date <= endDate)
            .OrderBy(t => t.Date)
            .Include(t => t.Payment.BankInfo)
            .AsNoTracking();

        var initialBalance = await _context
            .Transactions.Where(t => t.Date < startDate)
            .SumAsync(t =>
                t.Type.Equals(TransactionType.Income)
                    ? t.Payment.Amount
                    : -t.Payment.Amount
            );

        var expandedRecurrentTransactions = ExpandRecurrentTransactions(
            _context
                .Transactions.Where(t =>
                    !t.Payment.Frequency.Equals(RecurrenceType.OneTime)
                    && !t.Payment.Frequency.Equals(RecurrenceType.None)
                )
                .Include(t => t.Payment)
                .ToList(),
            startDate,
            endDate
        );

        var forecastData = transactions
            .ToList()
            .Concat(expandedRecurrentTransactions)
            .DistinctBy(x => new { x.Id, x.Date })
            .GroupBy(t => t.Date)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Date = g.Key,
                    Income = g.Where(t => t.Type.Equals(TransactionType.Income))
                        .Sum(t => t.Payment.Amount),
                    CardExpenses = g.Where(t =>
                            t.Type.Equals(TransactionType.Expense)
                            && t.Payment.Method.Equals(PaymentMethodType.CreditCard)
                        )
                        .Sum(t => t.Payment.Amount),
                    DebitExpenses = g.Where(t =>
                            t.Type.Equals(TransactionType.Expense)
                            && (
                                t.Payment.Method.Equals(PaymentMethodType.DebitCard)
                                || t.Payment.Method.Equals(PaymentMethodType.Pix)
                                || t.Payment.Method.Equals(PaymentMethodType.Cash)
                            )
                        )
                        .Sum(t => t.Payment.Amount),
                    OtherExpenses = g.Where(t =>
                            t.Type.Equals(TransactionType.Expense)
                            && t.Payment.Method.Equals(PaymentMethodType.Other)
                        )
                        .Sum(t => t.Payment.Amount),
                    TotalExpenses = g.Where(t => t.Type.Equals(TransactionType.Expense))
                        .Sum(t => t.Payment.Amount),
                }
            );

        var dateRange = Enumerable
            .Range(0, endDate.DayNumber - startDate.DayNumber + 1)
            .Select(offset => startDate.AddDays(offset))
            .ToList();

        decimal currentAmount = initialBalance;
        var projections = dateRange.Select(d =>
        {
            if (forecastData.TryGetValue(d, out var data))
            {
                currentAmount += data.Income - data.TotalExpenses;
                return new Projection()
                {
                    Date = d,
                    Income = data.Income,
                    CardExpenses = -data.CardExpenses,
                    DebitExpenses = -data.DebitExpenses,
                    OtherExpenses = -data.OtherExpenses,
                    TotalExpenses = data.TotalExpenses,
                    CurrentAmount = currentAmount,
                    Net = currentAmount,
                };
            }
            return new Projection()
            {
                Date = d,
                Income = 0m,
                CardExpenses = 0m,
                DebitExpenses = 0m,
                OtherExpenses = 0m,
                TotalExpenses = 0m,
                CurrentAmount = currentAmount,
                Net = currentAmount,
            };
        });

        return new ForecastResponse()
        {
            StartDate = startDate,
            Projections = projections,
        };
    }

    private IEnumerable<Transaction> ExpandRecurrentTransactions(
        IEnumerable<Transaction> recurrentTransactions,
        DateOnly startDate,
        DateOnly endDate
    )
    {
        return recurrentTransactions.SelectMany(recurrent =>
        {
            var dates = recurrent.Payment.Installment is null
                ? GenerateRecurringDates(
                    recurrent.Date,
                    endDate,
                    recurrent.Payment.Frequency
                )
                : GenerateInstallmentDates(
                    recurrent.Date,
                    endDate,
                    recurrent.Payment.Installment ?? 0
                );
            return dates
                .Where(d => d >= startDate && d <= endDate)
                .Select(d =>
                    TransactionModel.Create(
                        recurrent.Type,
                        recurrent.UserId,
                        recurrent.Description,
                        d,
                        new PaymentModel
                        {
                            Id = Guid.NewGuid(),
                            Amount = recurrent.Payment.Amount,
                            Method = recurrent.Payment.Method,
                            Currency = recurrent.Payment.Currency,
                            BankInfo = recurrent.Payment.BankInfo,
                            Frequency = recurrent.Payment.Frequency,
                        }
                    )
                );
        });
    }

    private static IEnumerable<DateOnly> GenerateRecurringDates(
        DateOnly start,
        DateOnly end,
        RecurrenceType recurrence
    )
    {
        var dates = new List<DateOnly>();
        var current = start;

        while (current <= end)
        {
            dates.Add(current);
            current = recurrence switch
            {
                RecurrenceType.Daily => current.AddDays(1),
                RecurrenceType.Weekly => current.AddDays(7),
                RecurrenceType.Monthly => current.AddMonths(1),
                RecurrenceType.Yearly => current.AddYears(1),
                _ => current,
            };
        }

        return dates.Distinct();
    }

    private static IEnumerable<DateOnly> GenerateInstallmentDates(
        DateOnly start,
        DateOnly end,
        int installment
    )
    {
        var dates = new List<DateOnly>();
        var current = start;

        for (int i = 0; i < installment; i++)
        {
            dates.Add(current);
            current = current.AddMonths(1);
        }

        return dates.Distinct();
    }
}
