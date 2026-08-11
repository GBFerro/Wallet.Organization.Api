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
using Wallet.Organization.Domain.Command.v1.SignUp;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Tests.Unit.Builders;

namespace Wallet.Organization.Tests.Unit.Api;

public class SignUpTest
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();

    private readonly IErrorMessageProvider _messageProvider =
        Substitute.For<IErrorMessageProvider>();

    private readonly AuthController _sut;

    public SignUpTest()
    {
        _messageProvider
            .GetMessage(Arg.Any<string>())
            .Returns(call => call.Arg<string>());

        _sut = new AuthController(_mediator, _messageProvider);
    }

    private void MediatorReturns(Result<SignUpResponse> result) =>
        _mediator
            .Send(Arg.Any<SignUpCommand>(), Arg.Any<CancellationToken>())
            .Returns(result);

    private static SignUpResponse ResponseFor(SignUpCommand command) =>
        SignUpResponse.FromModel(AuthFakers.PersistedFrom(command));

    [Fact]
    public async Task SignUp_WhenHandlerSucceeds_ShouldReturn201WithData()
    {
        var command = AuthFakers.SignUp().Generate();
        var response = ResponseFor(command);
        MediatorReturns(Result<SignUpResponse>.Success(response));

        var actionResult = await _sut.SignUp(
            command,
            TestContext.Current.CancellationToken
        );

        var objectResult = actionResult.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe((int)HttpStatusCode.Created);
        var body = objectResult.Value.ShouldBeOfType<ApiResponse<SignUpResponse>>();
        body.IsSuccess.ShouldBeTrue();
        body.Data.ShouldBe(response);
        body.Errors.ShouldBeEmpty();
        body.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public async Task SignUp_ShouldSendTheExactCommandToMediator()
    {
        var command = AuthFakers.SignUp().Generate();
        MediatorReturns(Result<SignUpResponse>.Success(ResponseFor(command)));

        await _sut.SignUp(command, TestContext.Current.CancellationToken);

        await _mediator.Received(1).Send(command, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SignUp_ShouldForwardCancellationTokenToMediator()
    {
        var command = AuthFakers.SignUp().Generate();
        MediatorReturns(Result<SignUpResponse>.Success(ResponseFor(command)));
        using var cts = new CancellationTokenSource();

        await _sut.SignUp(command, cts.Token);

        await _mediator.Received(1).Send(command, cts.Token);
    }

    [Theory]
    [InlineData(nameof(ErrorType.Conflict), StatusCodes.Status409Conflict)]
    [InlineData(nameof(ErrorType.Validation), StatusCodes.Status400BadRequest)]
    [InlineData(nameof(ErrorType.Unauthorized), StatusCodes.Status401Unauthorized)]
    [InlineData("AnyOtherCode", StatusCodes.Status500InternalServerError)]
    public async Task SignUp_WhenHandlerFails_ShouldMapErrorCodeToStatus(
        string errorCode,
        int expectedStatus
    )
    {
        var command = AuthFakers.SignUp().Generate();
        MediatorReturns(Result<SignUpResponse>.Failure(TestErrors.WithCode(errorCode)));

        var actionResult = await _sut.SignUp(
            command,
            TestContext.Current.CancellationToken
        );

        var objectResult = actionResult.ShouldBeOfType<ObjectResult>();
        objectResult.StatusCode.ShouldBe(expectedStatus);
        var body = objectResult.Value.ShouldBeOfType<ApiResponse<SignUpResponse>>();
        body.IsSuccess.ShouldBeFalse();
        body.Data.ShouldBeNull();
        body.Errors.ShouldHaveSingleItem();
        body.Errors[0].Code.ShouldBe(errorCode);
    }

    [Fact]
    public async Task SignUp_WhenHandlerFails_ShouldTranslateErrorMessages()
    {
        var command = AuthFakers.SignUp().Generate();
        _messageProvider
            .GetMessage(ErrorCatalog.AuthEmailAlreadyExists)
            .Returns("This email is already registered.");
        MediatorReturns(
            Result<SignUpResponse>.Failure(
                TestErrors.WithCode(
                    nameof(ErrorType.Conflict),
                    messageKey: ErrorCatalog.AuthEmailAlreadyExists
                )
            )
        );

        var actionResult = await _sut.SignUp(
            command,
            TestContext.Current.CancellationToken
        );

        var body = ((ObjectResult)actionResult).Value.ShouldBeOfType<
            ApiResponse<SignUpResponse>
        >();
        body.Errors[0].Message.ShouldBe("This email is already registered.");
        _messageProvider.Received(1).GetMessage(ErrorCatalog.AuthEmailAlreadyExists);
    }
}
