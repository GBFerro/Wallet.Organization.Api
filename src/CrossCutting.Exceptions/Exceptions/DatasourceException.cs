namespace Wallet.Organization.CrossCutting.Exceptions.Exceptions;

public class DatasourceException : Exception
{
    public DatasourceException()
        : base() { }

    public DatasourceException(string message)
        : base(message) { }

    public DatasourceException(string message, Exception innerException)
        : base(message, innerException) { }
}
