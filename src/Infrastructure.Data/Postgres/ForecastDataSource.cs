using Microsoft.EntityFrameworkCore;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.ForecastEngine;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using static Wallet.Organization.Domain.Command.v1.ForecastEngine.ForecastEngineResponse;

namespace Wallet.Organization.Infrastructure.Data.Postgres;

public class ForecastDataSource : IForecastDataSource
{
    private readonly AppDbContext _context;
    private readonly INotificationContext _notificationContext;

    public ForecastDataSource(
        AppDbContext appContext,
        INotificationContext notificationContext
    )
    {
        _context = appContext;
        _notificationContext = notificationContext;
    }

    public async Task<ForecastEngineResponse> GetForecastData(DateOnly startDate, DateOnly endDate)
    {
        var transactions = _context.Transactions
            .Include(t => t.Payment.BankInfo)
            .Where(t => t.Date >= startDate && t.Date <= endDate)
            .OrderBy(t => t.Date)
            .AsNoTracking();

        if (!transactions.Any())
        {
            _notificationContext.AddWarning(Warning.Custom("Empry.Transactions", "There aren't transactions in the period"));
        }

        var forecastData = transactions
            .GroupBy(t => t.Date)
            .ToDictionary(g => g.Key, g => new
            {
                Date = g.Key,
                Income = g
                    .Where(t => t.Type.Equals(TransactionEnum.Income))
                    .Sum(t => t.Payment.Amount),
                CardExpenses = g
                    .Where(t => t.Type.Equals(TransactionEnum.Expense) && t.Payment.Method.Equals(PaymentMethodEnum.CreditCard))
                    .Sum(t => t.Payment.Amount),
                DebitExpenses = g
                    .Where(
                        t => t.Type.Equals(TransactionEnum.Expense) && (t.Payment.Method.Equals(PaymentMethodEnum.DebitCard) || t.Payment.Method.Equals(PaymentMethodEnum.Pix) || t.Payment.Method.Equals(PaymentMethodEnum.Cash))
                    )
                    .Sum(t => t.Payment.Amount),
                OtherExpenses = g
                    .Where(t => t.Type.Equals(TransactionEnum.Expense) && t.Payment.Method.Equals(PaymentMethodEnum.Other))
                    .Sum(t => t.Payment.Amount),
                TotalExpenses = g
                    .Where(t => t.Type.Equals(TransactionEnum.Expense))
                    .Sum(t => t.Payment.Amount)
            });

        var dateRange = Enumerable.Range(0, endDate.DayNumber - startDate.DayNumber + 1)
          .Select(offset => startDate.AddDays(offset))
          .ToList();

        decimal currentAmount = 0;
        var projections = dateRange.Select(d =>
        {
            if (forecastData.TryGetValue(d, out var data))
            {
                currentAmount += data.Income - data.TotalExpenses;
                return new Projection()
                {
                    Date = d,
                    Income = data.Income,
                    CardExpenses = data.CardExpenses,
                    DebitExpenses = data.DebitExpenses,
                    OtherExpenses = data.OtherExpenses,
                    TotalExpenses = data.TotalExpenses,
                    CurrentAmount = currentAmount,
                    Net = currentAmount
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
                Net = currentAmount
            };
        });

        return new ForecastEngineResponse()
        {
            StartDate = startDate,
            Projections = projections
        };
    }
}
