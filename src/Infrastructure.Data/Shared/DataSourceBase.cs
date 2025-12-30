using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Infrastructure.Data.Shared;

public class DataSourceBase
{
    protected readonly INotificationContext _notificationContext;

    protected DataSourceBase(INotificationContext notificationContext)
    {
        _notificationContext = notificationContext;
    }

    protected async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception)
        {
            _notificationContext.AddError(
                Error.InternalServerError(ErrorCatalog.DatasourceUnexpected)
            );
            throw;
        }
    }

    protected T Execute<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception)
        {
            _notificationContext.AddError(
                Error.InternalServerError(ErrorCatalog.DatasourceUnexpected)
            );
            throw;
        }
    }

    protected async Task ExecuteAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception)
        {
            _notificationContext.AddError(
                Error.InternalServerError(ErrorCatalog.DatasourceUnexpected)
            );

            throw;
        }
    }

}
