using FluentAssertions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.RefreshToken;
using Wallet.Organization.Domain.Interfaces.v1.Context;
using Wallet.Organization.Domain.Interfaces.v1.DataSource;
using Wallet.Organization.Domain.Interfaces.v1.Security;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.RefreshToken;

public sealed class RefreshTokenHandlerTests : UnitTestBase
{
    private readonly Mock<IAuthDataSource> _authDataSource = new(MockBehavior.Strict);
    private readonly Mock<IJwtService> _jwtService = new(MockBehavior.Strict);
    private readonly Mock<IUserContext> _userContext = new(MockBehavior.Strict);

    private RefreshTokenHandler CreateSut() =>
        new(_authDataSource.Object, _jwtService.Object, _userContext.Object);

    [Fact]
    public async Task Should_ReturnUnauthorized_When_ValidateRefreshTokenThrowsSecurityTokenException()
    {
        // Arrange
        var sut = CreateSut();
        _jwtService
            .Setup(s => s.ValidateRefreshToken("malformed.jwt.token"))
            .Throws(new SecurityTokenMalformedException("bad token"));

        var cmd = new RefreshTokenCommand { RefreshToken = "malformed.jwt.token" };

        // Act
        var result = await sut.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().NotBeNullOrEmpty();
        result.Errors[0].Code.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        result.Errors[0].Message.Should().Be(ErrorCatalog.AuthInvalidRefreshToken);
    }

    [Fact]
    public async Task Should_Propagate_When_ValidateRefreshTokenThrowsUnexpectedException()
    {
        // Arrange
        var sut = CreateSut();
        _jwtService
            .Setup(s => s.ValidateRefreshToken("boom"))
            .Throws(new InvalidOperationException("infrastructure down"));

        var cmd = new RefreshTokenCommand { RefreshToken = "boom" };

        // Act
        var act = () => sut.Handle(cmd, CancellationToken.None);

        // Assert
        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("infrastructure down");
    }

    [Fact]
    public async Task Should_ReturnUnauthorized_When_ClaimsDictionaryIsNull()
    {
        // Arrange
        var sut = CreateSut();
        _jwtService
            .Setup(s => s.ValidateRefreshToken("ok.looking.token"))
            .Returns((Dictionary<string, System.Security.Claims.Claim>)null!);

        var cmd = new RefreshTokenCommand { RefreshToken = "ok.looking.token" };

        // Act
        var result = await sut.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        result.Errors[0].Message.Should().Be(ErrorCatalog.AuthInvalidRefreshToken);
    }
}
