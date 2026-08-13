using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.RefreshToken;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.RefreshToken;

public sealed class RefreshTokenValidatorTest
{
    private readonly RefreshTokenValidator _sut = new();

    private static RefreshTokenCommand With(string refreshToken) =>
        new() { RefreshToken = refreshToken };

    [Fact]
    public void Validate_WhenTokenIsPresent_ShouldPass()
    {
        var result = _sut.Validate(With("a.b.c"));

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenTokenIsBlank_ShouldFailAsInvalidRefreshToken(string token)
    {
        var result = _sut.Validate(With(token));

        result.IsValid.ShouldBeFalse();
        result
            .Errors.ShouldHaveSingleItem()
            .ErrorCode.ShouldBe(ErrorCatalog.AuthInvalidRefreshToken);
    }
}
