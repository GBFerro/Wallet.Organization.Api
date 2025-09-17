using System.Net;

namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public record Error(HttpStatusCode Code, string Message)
{
    public static Error InternalServerError => new(HttpStatusCode.InternalServerError, "An unexpected error occurred.");
    public static Error NotFound => new(HttpStatusCode.NotFound, "The requested resource was not found.");
    public static Error BadRequest => new(HttpStatusCode.BadRequest, "The request was invalid or cannot be served.");
    public static Error Unauthorized => new(HttpStatusCode.Unauthorized, "Authentication is required and has failed or has not yet been provided.");
    public static Error Forbidden => new(HttpStatusCode.Forbidden, "The request was valid, but the server is refusing action.");
    public static Error Conflict => new(HttpStatusCode.Conflict, "The request could not be completed due to a conflict with the current state of the resource.");

    public static Error Custom(HttpStatusCode code, string message) => new(code, message);
}

public record Warning(string Code, string Message)
{
    public static Warning None => new(string.Empty, string.Empty);
    public static Warning Custom(string code, string message) => new(code, message);
}

public class Result<T>
{
    public T Data { get; init; }
    public List<Error> Errors { get; init; } = new();
    public List<Warning> Warnings { get; init; } = new();
    public bool IsSuccess => Errors.Count == 0;

    private Result(T data) => Data = data;
    private Result(List<Error> errors) => Errors = errors;
    private Result(T data, List<Warning> warnings)
    {
        Data = data;
        Warnings = warnings;
    }

    public Result()
    {
    }

    public static Result<T> Success(T data) => new(data);
    public static Result<T> Success(T data, List<Warning> warnings) => new(data, warnings);
    public static Result<T> Failure(List<Error> errors) => new(errors);
    public static Result<T> Failure(Error error) => new([error]);

    public static Result<T> Failure(List<Error> errors, List<Warning> warnings = null) => new()
    {
        Data = default(T),
        Errors = errors,
        Warnings = warnings ?? new List<Warning>()
    };

    public void AddWarning(Warning warning) => Warnings.Add(warning);
    public void AddError(Error error) => Errors.Add(error);

    public Result<U> Map<U>(Func<T, U> transform)
    {
        return IsSuccess
            ? Result<U>.Success(transform(Data))
            : Result<U>.Failure(Errors);
    }

    public Result<U> Bind<U>(Func<T, Result<U>> nextOperation)
    {
        return IsSuccess
            ? nextOperation(Data)
            : Result<U>.Failure(Errors);
    }

    public static implicit operator Result<T>(T data) => Success(data);
    public static implicit operator Result<T>(Error error) => Failure(error);
    public static implicit operator Result<T>(List<Error> errors) => Failure(errors);
}

public class Result
{
    public List<Error> Errors { get; init; } = new();
    public List<Warning> Warnings { get; init; } = new();
    public bool IsSuccess => Errors.Count == 0;

    private Result() { }
    private Result(List<Error> errors) => Errors = errors;
    private Result(List<Warning> warnings) => Warnings = warnings;

    public static Result Success() => new();
    public static Result Success(List<Warning> warnings) => new(warnings);
    public static Result Failure(List<Error> errors) => new(errors);
    public static Result Failure(Error error) => new([error]);

    public void AddWarning(Warning warning) => Warnings.Add(warning);
    public void AddError(Error error) => Errors.Add(error);

    public static implicit operator Result(Error error) => Failure(error);
    public static implicit operator Result(List<Error> errors) => Failure(errors);
}
