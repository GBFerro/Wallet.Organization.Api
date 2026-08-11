using FluentValidation;
using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Api.Infrastructure;

public class ValidatorBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators
) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (!validators.Any())
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);
        var failures = validators
            .Select(validator => validator.Validate(context))
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next(cancellationToken);
        }

        var errors = failures
            .Select(f =>
                Error.BadRequest(
                    code: nameof(ErrorType.Validation),
                    message: string.IsNullOrWhiteSpace(f.ErrorCode)
                        ? f.ErrorMessage
                        : f.ErrorCode
                )
            )
            .ToList();

        return CreateFailureResult(errors);
    }

    private static TResponse CreateFailureResult(List<Error> errors)
    {
        var failureMethod = typeof(TResponse).GetMethod(
            nameof(Result<>.Failure),
            [typeof(IReadOnlyList<Error>), typeof(IReadOnlyList<Warning>)]
        );

        return (TResponse)failureMethod!.Invoke(null, [errors, null])!;
    }
}
