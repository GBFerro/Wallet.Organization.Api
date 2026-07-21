using System.Net;

namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public readonly record struct Error(HttpStatusCode Code, string Message)
{
    public static Error InternalServerError(
        string message = ErrorCatalog.InternalServer
    ) => new(HttpStatusCode.InternalServerError, message);

    public static Error NotFound(string message = ErrorCatalog.NotFound) =>
        new(HttpStatusCode.NotFound, message);

    public static Error BadRequest(string message = ErrorCatalog.BadRequest) =>
        new(HttpStatusCode.BadRequest, message);

    public static Error Unauthorized(string message = ErrorCatalog.Unauthorized) =>
        new(HttpStatusCode.Unauthorized, message);

    public static Error Forbidden(string message = ErrorCatalog.Forbidden) =>
        new(HttpStatusCode.Forbidden, message);

    public static Error Conflict(string message = ErrorCatalog.Conflict) =>
        new(HttpStatusCode.Conflict, message);

    public static Error Custom(HttpStatusCode code, string message) =>
        new(code, message);
}
