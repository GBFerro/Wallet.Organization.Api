using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public class UpdateTransactionHandler(ITransactionDataSource transactionDataSource)
    : IResultHandler<UpdateTransactionCommand, UpdateTransactionResponse>
{
    public async Task<Result<UpdateTransactionResponse>> Handle(
        UpdateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var updated = await transactionDataSource.UpdateTransactionAsync(
            request.Id,
            MapTransaction(request)
        );

        return Result<UpdateTransactionResponse>.Success(updated);
    }

    private static Transaction MapTransaction(UpdateTransactionCommand request) =>
        new()
        {
            Description = request.Description,
            Date = request.Date,
            Type = request.Type,
            Payment = new()
            {
                Amount = request.Payment.Amount,
                Currency = request.Payment.Currency,
                Method = request.Payment.Method,
                BankInfo = new()
                {
                    Name = request.Payment.BankInfo.Name,
                    Card = request.Payment.BankInfo.Card,
                },
            },
        };
}
