using FluentValidation;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;

namespace Wallet.Organization.Domain.Command.v1.DeleteTransaction;

public sealed class DeleteTransactionValidator
    : AbstractValidator<DeleteTransactionCommand>
{
    public DeleteTransactionValidator() =>
        RuleFor(x => x.Id).NotEmpty().WithErrorCode(ErrorCatalog.TransactionIdRequired);
}
