using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;

namespace Wallet.Organization.Api.Infrastructure;

public class ResultActionAttribute : ActionFilterAttribute
{
    private readonly IErrorMessageProvider _errorMessageProvider;

    public ResultActionAttribute(IErrorMessageProvider errorMessageProvider)
    {
        _errorMessageProvider = errorMessageProvider;
    }

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.Exception != null)
        {
            var error = Error.InternalServerError(
                _errorMessageProvider.GetMessage(context.Exception.Message)
            );
            var failureResult = Result<object>.Failure(error);
            context.Result = new ObjectResult(failureResult)
            {
                StatusCode = (int)error.Code,
            };
            context.ExceptionHandled = true;
            return;
        }
        base.OnActionExecuted(context);
    }
}
