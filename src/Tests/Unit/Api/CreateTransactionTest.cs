using System.Net;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Shouldly;
using Wallet.Organization.Api.Controller;
using Wallet.Organization.Api.Shared;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.CrossCutting.Exceptions.Configuration.Interface;
using Wallet.Organization.Domain.Command.v1.CreateTransaction;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Api;

public class CreateTransactionTest
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();

    private readonly IErrorMessageProvider _messageProvider =
        Substitute.For<IErrorMessageProvider>();

    private readonly TransactionController _sut;

    public CreateTransactionTest()
    {
        _messageProvider
            .GetMessage(Arg.Any<string>())
            .Returns(call => call.Arg<string>());

        _sut = new TransactionController(_mediator, _messageProvider);
    }

    private void MediatorReturns(Result<CreateTransactionResponse> result) =>
        _mediator
            .Send(Arg.Any<CreateTransactionCommand>(), Arg.Any<CancellationToken>())
            .Returns(result);

    [Fact]
    public async Task CreateTransaction_WhenHandlerSucceeds_ShouldReturn201WithData()
    {
        var command = TransactionFakers.Command().Generate();
        var response = CreateTransactionResponse.FromModel(
            TransactionFakers.PersistedFrom(command, Guid.NewGuid())
        );
        MediatorReturns(Result<CreateTransactionResponse>.Success(response));

        var actionResult = await _sut.CreateTransaction(command);

        var objectResult = actionResult.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe((int)HttpStatusCode.Created);
        var body = objectResult.Value.ShouldBeOfType<
            ApiResponse<CreateTransactionResponse>
        >();
        body.Data.ShouldBe(response);
        body.Errors.ShouldBeEmpty();
        body.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateTransaction_ShouldSendTheExactCommandToMediator()
    {
        var command = TransactionFakers.Command().Generate();
        MediatorReturns(
            Result<CreateTransactionResponse>.Success(
                CreateTransactionResponse.FromModel(
                    TransactionFakers.PersistedFrom(command, Guid.NewGuid())
                )
            )
        );

        await _sut.CreateTransaction(command);

        await _mediator.Received(1).Send(command, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(nameof(ErrorType.NotFound), StatusCodes.Status404NotFound)]
    [InlineData(nameof(ErrorType.Validation), StatusCodes.Status400BadRequest)]
    [InlineData(nameof(ErrorType.Conflict), StatusCodes.Status409Conflict)]
    [InlineData(
        nameof(ErrorType.Unprocessable),
        StatusCodes.Status422UnprocessableEntity
    )]
    [InlineData("QualquerOutroCodigo", StatusCodes.Status500InternalServerError)]
    public async Task CreateTransaction_WhenHandlerFails_ShouldMapErrorCodeToStatus(
        string errorCode,
        int expectedStatus
    )
    {
        var command = TransactionFakers.Command().Generate();
        var error = TestErrors.WithCode(errorCode);
        MediatorReturns(Result<CreateTransactionResponse>.Failure(error));

        var actionResult = await _sut.CreateTransaction(command);

        var objectResult = actionResult.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe(expectedStatus);
        var body = objectResult.Value.ShouldBeOfType<
            ApiResponse<CreateTransactionResponse>
        >();
        body.Data.ShouldBeNull();
        body.Errors.ShouldHaveSingleItem();
        body.Errors[0].Code.ShouldBe(errorCode);
    }

    [Fact]
    public async Task CreateTransaction_WhenHandlerFails_ShouldTranslateErrorMessages()
    {
        var command = TransactionFakers.Command().Generate();
        var error = TestErrors.WithCode(
            nameof(ErrorType.Validation),
            messageKey: "error.validation.amount"
        );
        _messageProvider
            .GetMessage("error.validation.amount")
            .Returns("O valor informado é inválido.");

        MediatorReturns(Result<CreateTransactionResponse>.Failure(error));

        var actionResult = await _sut.CreateTransaction(command);

        var body = ((ObjectResult)actionResult).Value.ShouldBeOfType<
            ApiResponse<CreateTransactionResponse>
        >();
        body.Errors[0].Message.ShouldBe("O valor informado é inválido.");
        _messageProvider.Received(1).GetMessage("error.validation.amount");
    }
}
