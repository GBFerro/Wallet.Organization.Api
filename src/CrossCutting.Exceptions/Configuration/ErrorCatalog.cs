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

    public const string ForecastPeriodInvalid = "error.forecast.period-invalid";

    public const string TransactionsNotFound = "error.transactions.not-found";
    public const string TransactionNotFound = "error.transaction.not-found";
    public const string TransactionsEmpty = "error.transactions.empty";
    public const string TransactionDescriptionRequired =
        "error.transaction.description-required";
    public const string TransactionDescriptionTooLong =
        "error.transaction.description-too-long";
    public const string TransactionDateRequired = "error.transaction.date-required";
    public const string TransactionTypeInvalid = "error.transaction.type-invalid";

    public const string PaymentRequired = "error.payment.required";
    public const string PaymentAmountInvalid = "error.payment.amount-invalid";
    public const string PaymentCurrencyInvalid = "error.payment.currency-invalid";
    public const string PaymentMethodInvalid = "error.payment.method-invalid";
    public const string PaymentFrequencyInvalid = "error.payment.frequency-invalid";
    public const string PaymentInstallmentInvalid = "error.payment.installment-invalid";
    public const string PaymentInstallmentRequiresMonthly =
        "error.payment.installment-requires-monthly";

    public const string BankNameRequired = "error.bank.name-required";
    public const string BankNameTooLong = "error.bank.name-too-long";
    public const string BankCardInvalid = "error.bank.card-invalid";

    public const string ExternalTimeout = "error.external.timeout";
    public const string ExternalFailure = "error.external.failure";
    public const string ExternalUnreachable = "error.external.unreachable";
}
