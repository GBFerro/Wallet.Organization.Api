using System.Net;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public class CreateTransactionHandler(
    ITransactionDataSource transactionDataSource,
    IUserContext userContext
) : IResultHandler<CreateTransactionCommand, CreateTransactionResponse>
{
    public async Task<Result<CreateTransactionResponse>> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        if (!userContext.IsAuthenticated || userContext.UserId is null)
        {
            return Result<CreateTransactionResponse>.Failure(
                Error.Custom(HttpStatusCode.Unauthorized, ErrorCatalog.Unauthorized)
            );
        }

        var transaction = TransactionModel.Create(
            type: request.Type,
            userId: userContext.UserId.Value,
            description: request.Description,
            date: request.Date,
            payment: PaymentModel.Create(
                amount: request.Payment.Amount,
                frequency: request.Payment.Frequency,
                installment: request.Payment.Installment,
                currency: request.Payment.Currency,
                method: request.Payment.Method,
                bankInfo: request.Payment.BankInfo is not null
                    ? BankModel.Create(
                        name: request.Payment.BankInfo.Name,
                        card: request.Payment.BankInfo.Card
                    )
                    : null
            )
        );

        var created = await transactionDataSource.CreateTransactionAsync(
            transaction,
            cancellationToken
        );

        if (created is null)
        {
            return Result<CreateTransactionResponse>.Failure(
                Error.Custom(
                    HttpStatusCode.UnprocessableEntity,
                    ErrorCatalog.UnprocessableEntity
                )
            );
        }

        return Result<CreateTransactionResponse>.Success(
            CreateTransactionResponse.FromEntity(created)
        );
    }
}
