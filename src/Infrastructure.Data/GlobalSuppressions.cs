// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.UserDataSource.UserExistsAsync(System.Guid)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.AuthDataSource.FindUserByEmailAsync(System.String)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.User}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.AuthDataSource.IsEmailRegisteredAsync(System.String)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.AuthDataSource.SignUpAsync(Wallet.Organization.Domain.Entities.User)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.User}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.ForecastDataSource.GetForecastDataAsync(System.DateOnly,System.DateOnly)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Command.v1.ForecastEngine.ForecastResponse}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.ForecastDataSource.GetForecastDataInternal(System.DateOnly,System.DateOnly)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Command.v1.ForecastEngine.ForecastResponse}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.CreateTransactionAsync(Wallet.Organization.Domain.Entities.Transaction)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.Transaction}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.DeleteTransactionAsync(System.Guid)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionByIdAsync(System.Guid)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.Transaction}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync~System.Threading.Tasks.Task{System.Collections.Generic.IEnumerable{Wallet.Organization.Domain.Entities.Transaction}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync(Wallet.Organization.Domain.RequestDTO.v1.Data.TransactionFilters)~System.Threading.Tasks.Task{System.Collections.Generic.IEnumerable{Wallet.Organization.Domain.Entities.Transaction}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.UpdateTransactionAsync(System.Guid,Wallet.Organization.Domain.Entities.Transaction)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.UserDataSource.FindUserByEmailAsync(System.String)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.User}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.UserDataSource.FindUserByIdAsync(System.Guid)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.User}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.UserDataSource.UserExistsAsync(System.String)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Shared.DataSourceBase.ExecuteAsync(System.Func{System.Threading.Tasks.Task{Wallet.Organization.CrossCutting.Exceptions.Configuration.Result}})~System.Threading.Tasks.Task{Wallet.Organization.CrossCutting.Exceptions.Configuration.Result}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Shared.DataSourceBase.ExecuteAsync``1(System.Func{System.Threading.Tasks.Task{``0}})~System.Threading.Tasks.Task{``0}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.CreateTransactionAsync(Wallet.Organization.Domain.Entities.Transaction,System.Threading.CancellationToken)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.Transaction}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.DeleteTransactionAsync(System.Guid,System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionByIdAsync(System.Guid,System.Threading.CancellationToken)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Entities.Transaction}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync(System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Collections.Generic.IEnumerable{Wallet.Organization.Domain.Entities.Transaction}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync(Wallet.Organization.Domain.RequestDTO.v1.Data.TransactionFilters,System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Collections.Generic.IEnumerable{Wallet.Organization.Domain.Entities.Transaction}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.UpdateTransactionAsync(System.Guid,Wallet.Organization.Domain.Entities.Transaction,System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.CreateTransactionAsync(Wallet.Organization.Domain.Models.v1.TransactionModel,System.Threading.CancellationToken)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Models.v1.TransactionModel}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync(System.Threading.CancellationToken)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Models.v1.TransactionModel}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync(Wallet.Organization.Domain.RequestDTO.v1.Data.TransactionFilters,System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Collections.Generic.IEnumerable{Wallet.Organization.Domain.Models.v1.TransactionModel}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.UpdateTransactionAsync(System.Guid,Wallet.Organization.Domain.Models.v1.TransactionModel,System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Boolean}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.AuthDataSource.FindUserByEmailAsync(System.String)~System.Threading.Tasks.Task{User}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.AuthDataSource.SignUpAsync(User)~System.Threading.Tasks.Task{User}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionByIdAsync(System.Guid,System.Threading.CancellationToken)~System.Threading.Tasks.Task{Wallet.Organization.Domain.Models.v1.TransactionModel}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.TransactionDataSource.SearchTransactionsAsync(System.Threading.CancellationToken)~System.Threading.Tasks.Task{System.Collections.Generic.IEnumerable{Wallet.Organization.Domain.Models.v1.TransactionModel}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.UserDataSource.FindUserByEmailAsync(System.String)~System.Threading.Tasks.Task{System.Nullable{User}}"
)]
[assembly: SuppressMessage(
    "Usage",
    "MA0004:Use Task.ConfigureAwait",
    Justification = "<Pending>",
    Scope = "member",
    Target = "~M:Wallet.Organization.Infrastructure.Data.Postgres.UserDataSource.FindUserByIdAsync(System.Guid)~System.Threading.Tasks.Task{System.Nullable{User}}"
)]
