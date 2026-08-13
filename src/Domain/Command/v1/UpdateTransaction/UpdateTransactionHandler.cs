using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public class UpdateTransactionHandler(
    ITransactionDataSource transactionDataSource,
    IUserContext userContext
) : IResultHandler<UpdateTransactionCommand, UpdateTransactionResponse>
{
    public async Task<Result<UpdateTransactionResponse>> Handle(
        UpdateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        if (!userContext.IsAuthenticated || userContext.UserId is null)
        {
            return Result<UpdateTransactionResponse>.Failure(
                Error.Unauthorized(
                    code: nameof(ErrorType.Unauthorized),
                    message: ErrorCatalog.AuthUnauthorized
                )
            );
        }

        var existing = await transactionDataSource.SearchTransactionByIdAsync(
            request.Id,
            cancellationToken
        );

        if (existing is null)
        {
            return Result<UpdateTransactionResponse>.Failure(
                Error.NotFound(
                    code: nameof(ErrorType.NotFound),
                    message: ErrorCatalog.TransactionNotFound
                )
            );
        }

        Apply(request, existing);

        var updated = await transactionDataSource.UpdateTransactionAsync(
            existing,
            cancellationToken
        );

        return updated is null
            ? Result<UpdateTransactionResponse>.Failure(
                Error.NotFound(
                    code: nameof(ErrorType.NotFound),
                    message: ErrorCatalog.TransactionNotFound
                )
            )
            : Result<UpdateTransactionResponse>.Success(
                UpdateTransactionResponse.FromModel(updated)
            );
    }

    private static void Apply(UpdateTransactionCommand request, TransactionModel target)
    {
        target.UpdateDetails(request.Type, request.Description, request.Date);

        if (target.Payment is null)
        {
            target.SetPayment(NewPayment(request.Payment));
            return;
        }

        target.Payment.UpdateDetails(
            amount: request.Payment.Amount,
            frequency: request.Payment.Frequency,
            method: request.Payment.Method,
            currency: request.Payment.Currency,
            installment: request.Payment.Installment
        );

        ApplyBankInfo(request.Payment.BankInfo, target.Payment);
    }

    private static void ApplyBankInfo(
        UpdateTransactionCommand.BankCommand? request,
        PaymentModel target
    )
    {
        if (request is null)
        {
            target.SetBankInfo(null);
            return;
        }

        if (target.BankInfo is null)
        {
            target.SetBankInfo(BankModel.Create(request.Name, request.Card));
            return;
        }

        target.BankInfo.UpdateDetails(request.Name, request.Card);
    }

    private static PaymentModel NewPayment(
        UpdateTransactionCommand.PaymentCommand request
    ) =>
        PaymentModel.Create(
            amount: request.Amount,
            frequency: request.Frequency,
            installment: request.Installment,
            currency: request.Currency,
            method: request.Method,
            bankInfo: request.BankInfo is null
                ? null
                : BankModel.Create(request.BankInfo.Name, request.BankInfo.Card)
        );
}
