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
