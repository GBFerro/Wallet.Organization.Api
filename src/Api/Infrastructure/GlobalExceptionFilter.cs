using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Api.Infrastructure;

public class GlobalExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        Error? error = context.Exception switch
        {
            ValidationException => Error.BadRequest(),
            UnauthorizedAccessException => Error.Unauthorized(),
            _ => null,
        };

        if (error is null)
        {
            return;
        }

        var result = Result<object>.Failure(new List<Error> { error.Value });

        context.Result = new ObjectResult(
            new
            {
                error = result.Errors[0].Message,
                code = result.Errors[0].Code,
                stackTrace = context.Exception.StackTrace,
            }
        )
        {
            StatusCode = (int)error.Value.Code,
        };
    }
}
