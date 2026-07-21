namespace Wallet.Organization.CrossCutting.Exceptions.Configuration;

public abstract class ResultBase(
    IReadOnlyList<Error> errors,
    IReadOnlyList<Warning>? warnings
)
{
    public IReadOnlyList<Error> Errors { get; } = errors ?? [];
    public IReadOnlyList<Warning> Warnings { get; } = warnings ?? [];
    public bool IsSuccess => Errors.Count == 0;
}

public class Result<TValue> : ResultBase
{
    public TValue Data { get; }

    private Result(TValue data, IReadOnlyList<Warning>? warnings = null)
        : base([], warnings)
    {
        Data = data;
    }

    private Result(IReadOnlyList<Error> errors, IReadOnlyList<Warning>? warnings = null)
        : base(errors, warnings)
    {
        Data = default!;
    }

    public static Result<TValue> Success(
        TValue data,
        IReadOnlyList<Warning>? warnings = null
    ) => new(data, warnings);

    public static Result<TValue> Failure(
        IReadOnlyList<Error> errors,
        IReadOnlyList<Warning>? warnings = null
    )
    {
        if (errors is null || errors.Count == 0)
        {
            throw new ArgumentException(
                "Failure requer ao menos um erro.",
                nameof(errors)
            );
        }
        return new(errors, warnings);
    }

    public static Result<TValue> Failure(Error error) => new([error]);

    public TResult Match<TResult>(
        Func<TValue, TResult> onSuccess,
        Func<IReadOnlyList<Error>, TResult> onFailure
    ) => IsSuccess ? onSuccess(Data) : onFailure(Errors);

    public Result<TNext> Bind<TNext>(Func<TValue, Result<TNext>> next) =>
        IsSuccess ? next(Data) : Result<TNext>.Failure(Errors, Warnings);
}

public class Result : ResultBase
{
    private Result(IReadOnlyList<Error> errors, IReadOnlyList<Warning> warnings)
        : base(errors, warnings) { }

    public static Result Success(IReadOnlyList<Warning> warnings) => new([], warnings);

    public static Result Failure(
        IReadOnlyList<Error> errors,
        IReadOnlyList<Warning> warnings
    ) => new(errors, warnings);

    public static Result Failure(Error error) => new([error], []);
}
