using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Command.v1.SignUp;

public sealed class SignUpValidator : AbstractValidator<SignUpCommand>
{
    private const int PasswordMinimumLength = 8;
    private const int UsernameMaximumLength = 100;

    public SignUpValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.UserEmailRequired)
            .EmailAddress()
            .WithErrorCode(ErrorCatalog.UserEmailInvalid)
            .Must(email => !email.Trim().Any(char.IsWhiteSpace))
            .WithErrorCode(ErrorCatalog.UserEmailInvalid);

        RuleFor(x => x.Username)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.UserUsernameRequired)
            .MaximumLength(UsernameMaximumLength)
            .WithErrorCode(ErrorCatalog.UserUsernameTooLong);

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.UserPasswordRequired);

        When(x => !string.IsNullOrWhiteSpace(x.Password), ValidatePasswordStrength());
    }

    private Action ValidatePasswordStrength() =>
        () =>
        {
            RuleFor(x => x.Password)
                .MinimumLength(PasswordMinimumLength)
                .WithErrorCode(ErrorCatalog.UserPasswordTooShort);

            RuleFor(x => x.Password)
                .Must(password => password.Any(char.IsUpper))
                .WithErrorCode(ErrorCatalog.UserPasswordMissingUppercase);

            RuleFor(x => x.Password)
                .Must(password => password.Any(char.IsLower))
                .WithErrorCode(ErrorCatalog.UserPasswordMissingLowercase);

            RuleFor(x => x.Password)
                .Must(password => password.Any(char.IsDigit))
                .WithErrorCode(ErrorCatalog.UserPasswordMissingDigit);
        };
}
