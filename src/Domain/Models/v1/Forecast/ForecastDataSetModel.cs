namespace Wallet.Organization.Domain.Models.v1.Forecast;

public sealed record ForecastDataSetModel(
    decimal OneOffBalanceBeforeWindow,
    IReadOnlyList<TransactionModel> OneOffTransactionsInWindow,
    IReadOnlyList<TransactionModel> RecurringTemplates
);
