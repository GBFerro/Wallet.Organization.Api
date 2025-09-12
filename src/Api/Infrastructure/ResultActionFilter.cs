using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Api.Infrastructure;

public class ResultActionFilter : ActionFilterAttribute
{
    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception != null)
        {
            var error = new Error(HttpStatusCode.InternalServerError, context.Exception.Message);
            var failureResult = Result<object>.Failure(new List<Error> { error });
            context.Result = new OkObjectResult(failureResult);
            context.ExceptionHandled = true;
            return;
        }

        if (context.Result is OkObjectResult okResult)
        {
            var successResult = Result<object>.Success(okResult.Value);
            context.Result = new OkObjectResult(successResult);
        }
        else if (context.Result is ObjectResult objectResult)
        {
            var statusCode = objectResult.StatusCode ?? 200;
            if (statusCode >= 200 && statusCode < 300)
            {
                var successResult = Result<object>.Success(objectResult.Value);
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
