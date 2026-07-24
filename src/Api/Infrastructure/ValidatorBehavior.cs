using FluentValidation;
using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure;

public class ValidatorBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    IErrorMessageProvider catalog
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
            {
                var message = !string.IsNullOrWhiteSpace(f.ErrorCode)
                    ? catalog.GetMessage(f.ErrorCode)
                    : f.ErrorMessage;

                return Error.BadRequest(
                    message: message,
                    code: f.ErrorCode ?? ErrorCatalog.BadRequest
                );
            })
            .ToList();

        return CreateFailureResult(errors);
    }

    private static TResponse CreateFailureResult(List<Error> errors)
    {
        var failureMethod = typeof(TResponse).GetMethod(
            nameof(Result<>.Failure),
            [typeof(List<Error>)]
        );

        return (TResponse)failureMethod!.Invoke(null, [errors])!;
    }
}
