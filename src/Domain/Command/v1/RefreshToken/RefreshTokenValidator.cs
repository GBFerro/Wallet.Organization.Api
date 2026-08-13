using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public sealed class RefreshTokenValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .WithErrorCode(ErrorCatalog.AuthInvalidRefreshToken);
    }
}
