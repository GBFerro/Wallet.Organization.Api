using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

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
        var updated = await transactionDataSource.UpdateTransactionAsync(
            request.Id,
            Transaction.Create(
                request.Type,
                userContext.UserId!.Value,
                request.Description,
                request.Date,
                new Payment
                {
                    Amount = request.Payment.Amount,
                    Currency = request.Payment.Currency,
                    Method = request.Payment.Method,
                    BankInfo = request.Payment.BankInfo is not null
                        ? new Bank
                        {
                            Name = request.Payment.BankInfo.Name,
                            Card = request.Payment.BankInfo.Card,
                        }
                        : null,
                }
            )
        );

        return Result<UpdateTransactionResponse>.Success(updated);
    }
}
