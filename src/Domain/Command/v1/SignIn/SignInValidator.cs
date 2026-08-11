using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Command.v1.SignIn;

public sealed class SignInValidator : AbstractValidator<SignInCommand>
{
    public SignInValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithErrorCode(ErrorCatalog.UserEmailRequired);

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.AuthInvalidCredentials);
    }
}
