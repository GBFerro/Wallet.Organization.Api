namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public enum ErrorType
{
    Unauthorized,
    Forbidden,
    Validation,
    NotFound,
    Conflict,
    Unprocessable,
    NotImplemented,
    Unexpected,
}
