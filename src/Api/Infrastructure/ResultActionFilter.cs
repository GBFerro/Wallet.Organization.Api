using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure;

public class ResultActionAttribute : ActionFilterAttribute
{
    private readonly INotificationContext _notificationContext;
    public ResultActionAttribute(INotificationContext notificationContext)
    {
        _notificationContext = notificationContext;
    }

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception != null)
        {
            var error = new Error(HttpStatusCode.InternalServerError, context.Exception.Message);
            var failureResult = Result<object>.Failure(new List<Error> { error });
            context.Result = new ObjectResult(failureResult) { StatusCode = (int)HttpStatusCode.InternalServerError };
            context.ExceptionHandled = true;
            return;
        }

        if (_notificationContext.HasErrors)
        {
            var primaryError = _notificationContext.Errors.First();
            var statusCode = (int)primaryError.Code;

            var failureResult = Result<object>.Failure(
                _notificationContext.Errors,
                _notificationContext.Warnings
            );

            context.Result = new ObjectResult(failureResult) { StatusCode = statusCode };
            return;
        }

        if (context.Result is OkObjectResult okResult)
        {
            var successResult = Result<object>.Success(okResult.Value);

            if (_notificationContext.HasWarnings)
            {
                successResult.Warnings.AddRange(_notificationContext.Warnings);
            }
            context.Result = new OkObjectResult(successResult);
        }
        else if (context.Result is ObjectResult objectResult)
        {
            var statusCode = objectResult.StatusCode ?? 200;
            if (statusCode >= 200 && statusCode < 300)
            {
                var successResult = Result<object>.Success(objectResult.Value);
                if (_notificationContext.HasWarnings)
                {
                    successResult.Warnings.AddRange(_notificationContext.Warnings);
                }
                context.Result = new ObjectResult(successResult) { StatusCode = statusCode };
            }
            else
            {
                var httpStatusCode = (HttpStatusCode)statusCode;
                var error = new Error(httpStatusCode, "Request failed");
                var failureResult = Result<object>.Failure(new List<Error> { error });
                context.Result = new ObjectResult(failureResult) { StatusCode = statusCode };
            }
        }

        base.OnActionExecuted(context);
    }
}
