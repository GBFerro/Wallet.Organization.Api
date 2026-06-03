namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public class Result<T>
{
    public T Data { get; }
    public List<Error> Errors { get; set; }
    public List<Warning> Warnings { get; set; }
    public bool IsSuccess => Errors.Count == 0;

    private Result(T data, List<Warning> warnings = null)
    {
        Data = data;
        Errors = [];
        Warnings = warnings ?? [];
    }

    private Result(List<Error> errors, List<Warning> warnings = null)
    {
        Data = default!;
        Errors = errors ?? [];
        Warnings = warnings ?? [];
    }

    public static Result<T> Success(T data, List<Warning> warnings = null) =>
        new(data, warnings);

    public static Result<T> Failure(
        List<Error> errors,
        List<Warning> warnings = null
    ) => new(errors, warnings);

    public static Result<T> Failure(Error error) => new([error]);

    public static implicit operator Result<T>(T data) => Success(data);

    public static implicit operator Result<T>(Error error) => Failure(error);

    public static implicit operator Result<T>(List<Error> errors) => Failure(errors);
}

public class Result
{
    public List<Error> Errors { get; }
    public List<Warning> Warnings { get; }
    public bool IsSuccess => Errors.Count == 0;

    private Result(List<Error> errors = null, List<Warning> warnings = null)
    {
        Errors = errors ?? [];
        Warnings = warnings ?? [];
    }

    public static Result Success(List<Warning> warnings = null) => new(null, warnings);

    public static Result Failure(List<Error> errors, List<Warning> warnings = null) =>
        new(errors, warnings);

    public static Result Failure(Error error) => new([error]);

    public static implicit operator Result(Error error) => Failure(error);

    public static implicit operator Result(List<Error> errors) => Failure(errors);
}
