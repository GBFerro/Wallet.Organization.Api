using MediatR;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Entities.v1;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.Postgres;

namespace Wallet.Organization.Domain.Command.v1.UpdateTransaction;

public class UpdateTransactionHandler : IRequestHandler<UpdateTransactionCommand, Unit>
{
    private readonly ITransactionDataSource _postgresDataSource;
    private readonly INotificationContext _notificationContext;
    private readonly IUserContext _userContext;

    public UpdateTransactionHandler(
        ITransactionDataSource postgresDataSource,
        INotificationContext notificationContext,
        IUserContext userContext
    )
    {
        _postgresDataSource = postgresDataSource;
        _notificationContext = notificationContext;
        _userContext = userContext;
    }

    public async Task<Unit> Handle(UpdateTransactionCommand request, CancellationToken cancellationToken)
    {
        var userId = _userContext.UserId;
        await _postgresDataSource.UpdateTransaction(request.Id, MapTransaction(request));
        return Unit.Value;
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
                Card = request.Payment.BankInfo.Card
            }
        }
    };
}
