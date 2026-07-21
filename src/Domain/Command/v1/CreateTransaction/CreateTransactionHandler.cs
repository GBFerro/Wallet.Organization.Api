using System.Net;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public class CreateTransactionHandler(ITransactionDataSource transactionDataSource)
    : IResultHandler<CreateTransactionCommand, CreateTransactionResponse>
{
    public async Task<Result<CreateTransactionResponse>> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var transaction = await transactionDataSource.CreateTransactionAsync(
            MapTransaction(request)
        );

        if (transaction is null)
        {
            return Result<CreateTransactionResponse>.Failure(
                Error.Custom(
                    HttpStatusCode.UnprocessableEntity,
                    ErrorCatalog.UnprocessableEntity
                )
            );
        }

        return Result<CreateTransactionResponse>.Success(
            CreateTransactionResponse.FromEntity(transaction)
        );
    }

    private static Transaction MapTransaction(CreateTransactionCommand request) =>
        new()
        {
            Description = request.Description,
            Date = request.Date,
            Type = request.Type,
            Payment = new()
            {
                Amount = request.Payment.Amount,
                Frequency = request.Payment.Frequency,
                Installment = request.Payment.Installment,
                Currency = request.Payment.Currency,
                Method = request.Payment.Method,
                BankInfo = request.Payment.BankInfo is not null
                    ? new()
                    {
                        Name = request.Payment.BankInfo.Name,
                        Card = request.Payment.BankInfo.Card,
                    }
                    : null,
            },
        };
}
