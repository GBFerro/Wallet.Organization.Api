using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;
using Wallet.Organization.Domain.Interfaces.v1.ResultMediatr;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public class UpdateTransactionHandler
    : IResultHandler<UpdateTransactionCommand, UpdateTransactionResponse>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public UpdateTransactionHandler(ITransactionDataSource postgresDataSource)
    {
        _postgresDataSource = postgresDataSource;
    }

    public async Task<Result<UpdateTransactionResponse>> Handle(
        UpdateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var updated = await _postgresDataSource.UpdateTransactionAsync(
            request.Id,
            MapTransaction(request)
        );

        return Result<UpdateTransactionResponse>.Success(updated);
    }

    private Transaction MapTransaction(UpdateTransactionCommand request) =>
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
