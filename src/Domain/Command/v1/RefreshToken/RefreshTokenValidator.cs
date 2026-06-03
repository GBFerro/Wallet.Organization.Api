using FluentValidation;

namespace Wallet.Organization.Domain.Command.v1.RefreshToken;

public class RefreshTokenValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenValidator() { }
}
