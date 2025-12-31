using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Exceptions;

namespace Wallet.Organization.Infrastructure.Data.Shared;

public class DataSourceBase
{
    protected async Task<Result> ExecuteAsync(Func<Task<Result>> operation)
    {
        try
        {
            return await operation();
        }
        catch (Exception)
        {
            throw new DatasourceException(ErrorCatalog.DatasourceUnexpected);
        }
    }

    protected async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (Exception)
        {
            throw new DatasourceException(ErrorCatalog.DatasourceUnexpected);
        }
    }
}
