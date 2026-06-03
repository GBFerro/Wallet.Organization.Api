using FluentValidation;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public class CreateTransactionValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Description is required.")
            .MaximumLength(250)
            .WithMessage("Description must not exceed 250 characters.");

        RuleFor(x => x.Date).NotEmpty().WithMessage("Date is required.");
    }
}
