using MediatR;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Domain.Command.v1.CreateTransaction;

public class CreateTransactionHandler : IRequestHandler<CreateTransactionCommand, CreateTransactionResponse?>
{
    private readonly ITransactionDataSource _postgresDataSource;

    public CreateTransactionHandler(ITransactionDataSource postgresDataSource)
    {
        _postgresDataSource = postgresDataSource;
    }

    public async Task<CreateTransactionResponse?> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        var transaction = await _postgresDataSource.CreateTransaction(MapTransaction(request));
        if (transaction is null)
            return null;

        return (CreateTransactionResponse)transaction;
    }

    private Transaction MapTransaction(CreateTransactionCommand request) =>
        new()
        {
            Id = request.Id,
            Description = request.Description,
            Date = request.Date,
            Type = request.Type,
            Payment = new()
            {
                Id = request.Payment.Id,
                Amount = request.Payment.Amount,
                Frequency = request.Payment.Frequency,
                Installment = request.Payment.Installment,
                Currency = request.Payment.Currency,
                Method = request.Payment.Method,
                BankInfo = request.Payment.BankInfo is not null ? new()
                {
                    Id = request.Payment.BankInfo.Id,
                    Name = request.Payment.BankInfo.Name,
                    Card = request.Payment.BankInfo.Card
                } : null
            }
        };
}
