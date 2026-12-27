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
    public const string AuthUserIdMissing = "error.auth.user-id-missing";
    public const string AuthTokenRequired = "error.auth.token-required";

    public const string UserEmailRequired = "error.user.email-required";
    public const string UserEmailInvalid = "error.user.email-invalid";
    public const string UserUsernameRequired = "error.user.username-required";
    public const string UserUsernameTooLong = "error.user.username-too-long";
    public const string UserPasswordRequired = "error.user.password-required";
    public const string UserPasswordTooShort = "error.user.password-too-short";
    public const string UserPasswordMissingUppercase =
        "error.user.password-missing-uppercase";
    public const string UserPasswordMissingLowercase =
        "error.user.password-missing-lowercase";
    public const string UserPasswordMissingDigit = "error.user.password-missing-digit";

    public const string ForecastPeriodInvalid = "error.forecast.period-invalid";
    public const string ForecastRecurrenceNotSupported =
        "error.forecast.recurrence-not-supported";
    public const string ForecastProjectionCountMismatch =
        "error.forecast.projection-count-mismatch";

    public const string DateRangeInvalid = "error.date-range.invalid";

    public const string ResultFailureRequiresError =
        "error.result.failure-requires-error";

    public const string ConfigAppSettingsMissing = "error.config.app-settings-missing";
    public const string ConfigConnectionStringMissing =
        "error.config.connection-string-missing";

    public const string TransactionsNotFound = "error.transactions.not-found";
    public const string TransactionNotFound = "error.transaction.not-found";
    public const string TransactionsEmpty = "error.transactions.empty";
    public const string TransactionDescriptionRequired =
        "error.transaction.description-required";
    public const string TransactionDescriptionTooLong =
        "error.transaction.description-too-long";
    public const string TransactionDateRequired = "error.transaction.date-required";
    public const string TransactionIdRequired = "error.transaction.id-required";
    public const string TransactionTypeInvalid = "error.transaction.type-invalid";
    public const string TransactionUserRequired = "error.transaction.user-required";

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

    public const string CardUserRequired = "error.card.user-required";
    public const string CardIssuerRequired = "error.card.issuer-required";
    public const string CardNicknameRequired = "error.card.nickname-required";
    public const string CardNicknameTooLong = "error.card.nickname-too-long";
    public const string CardLastFourDigitsInvalid =
        "error.card.last-four-digits-invalid";
    public const string CardClosingDayInvalid = "error.card.closing-day-invalid";
    public const string CardDueDayInvalid = "error.card.due-day-invalid";

    public const string ExternalTimeout = "error.external.timeout";
    public const string ExternalFailure = "error.external.failure";
    public const string ExternalUnreachable = "error.external.unreachable";
}
