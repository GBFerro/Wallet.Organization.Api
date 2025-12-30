namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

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
    public Result() { }

    public static Result<T> Success(T data) => new(data);
    public static Result<T> Success(T data, List<Warning> warnings) => new(data, warnings);
    public static Result<T> Failure(List<Error> errors) => new(errors);
    public static Result<T> Failure(Error error) => new([error]);

    public static Result<T> Failure(List<Error> errors, List<Warning> warnings = null) => new()
    {
        Data = default,
        Errors = errors,
        Warnings = warnings ?? []
    };

    public void AddWarning(Warning warning) => Warnings.Add(warning);
    public void AddError(Error error) => Errors.Add(error);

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
