namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public readonly record struct Error(string Type, string Code)
{
    public static Error InternalServerError(
        string code = ErrorCatalog.InternalServer
    ) => new(nameof(ErrorType.Unexpected), code);

    public static Error NotFound(string code = ErrorCatalog.NotFound) =>
        new(nameof(ErrorType.NotFound), code);

    public static Error BadRequest(string code = ErrorCatalog.BadRequest) =>
        new(nameof(ErrorType.Validation), code);

    public static Error Unauthorized(string code = ErrorCatalog.Unauthorized) =>
        new(nameof(ErrorType.Unauthorized), code);

    public static Error Forbidden(string code = ErrorCatalog.Forbidden) =>
        new(nameof(ErrorType.Forbidden), code);

    public static Error Conflict(string code = ErrorCatalog.Conflict) =>
        new(nameof(ErrorType.Conflict), code);

    public static Error Unprocessable(string code = ErrorCatalog.UnprocessableEntity) =>
        new(nameof(ErrorType.Unprocessable), code);

    public static Error NotImplemented(string code = ErrorCatalog.NotImplemented) =>
        new(nameof(ErrorType.NotImplemented), code);
}
