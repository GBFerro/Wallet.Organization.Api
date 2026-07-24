namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public readonly record struct Error(string Code, string Message)
{
    public static Error InternalServerError(
        string code = ErrorCatalog.InternalServer,
        string message = ErrorCatalog.InternalServer
    ) => new(code, message);

    public static Error NotFound(
        string code = ErrorCatalog.NotFound,
        string message = ErrorCatalog.NotFound
    ) => new(code, message);

    public static Error BadRequest(
        string code = ErrorCatalog.BadRequest,
        string message = ErrorCatalog.BadRequest
    ) => new(code, message);

    public static Error Unauthorized(
        string code = ErrorCatalog.Unauthorized,
        string message = ErrorCatalog.Unauthorized
    ) => new(code, message);

    public static Error Forbidden(
        string code = ErrorCatalog.Forbidden,
        string message = ErrorCatalog.Forbidden
    ) => new(code, message);

    public static Error Conflict(
        string code = ErrorCatalog.Conflict,
        string message = ErrorCatalog.Conflict
    ) => new(code, message);

    public static Error Custom(string code) => new(code, code);
}
