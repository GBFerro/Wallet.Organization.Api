namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public static class ErrorCatalog
{
    public const string Unexpected = "global.error.unexpected";
    public const string InternalServer = "global.error.internal-server";
    public const string ServiceUnavailable = "global.error.service-unavailable";
    public const string Forbidden = "global.error.forbidden";
    public const string Generic = "global.error.generic";
    public const string BadRequest = "global.error.bad-request";
    public const string Conflict = "global.error.conflict";
    public const string NotFound = "global.error.not-found";
    public const string Unauthorized = "global.error.unauthorized";
    public const string UnprocessableEntity = "global.error.unprocessable-entity";
    public const string NotImplemented = "global.error.not-implemented";
    public const string SessionExpired = "global.error.session-expired";
    public const string DatasourceUnexpected = "global.error.datasource.unexpected";

    public const string AuthUnauthorized = "error.auth.unauthorized";
    public const string AuthForbidden = "error.auth.forbidden";
    public const string AuthUserNotRegistered = "error.auth.user-not-registered";
    public const string AuthUserNotFound = "error.auth.user-not-found";
    public const string AuthInvalidCredentials = "error.auth.invalid-credentials";
    public const string AuthEmailAlreadyExists = "error.auth.email-already-exists";
    public const string AuthInvalidRefreshToken = "error.auth.invalid-refresh-token";

    public const string TransactionsNotFound = "error.transactions.not-found";
    public const string TransactionNotFound = "error.transaction.not-found";
    public const string TransactionsEmpty = "error.transactions.empty";

    public const string ExternalTimeout = "error.external.timeout";
    public const string ExternalFailure = "error.external.failure";
    public const string ExternalUnreachable = "error.external.unreachable";
}
