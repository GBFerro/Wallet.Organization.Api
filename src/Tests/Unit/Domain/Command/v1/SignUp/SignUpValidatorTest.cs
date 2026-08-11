using FluentValidation.Results;
using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Command.v1.SignUp;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.SignUp;

public sealed class SignUpValidatorTest
{
    private const string ValidEmail = "ada@wallet.dev";
    private const string ValidUsername = "ada";
    private const string ValidPassword = "Str0ngPassword";

    private readonly SignUpValidator _sut = new();

    private static SignUpCommand With(
        string email = ValidEmail,
        string username = ValidUsername,
        string password = ValidPassword
    ) =>
        new()
        {
            Email = email,
            Username = username,
            Password = password,
        };

    private static string Codes(ValidationResult result) =>
        string.Join(", ", result.Errors.Select(e => e.ErrorCode));

    private static void ShouldFailWith(ValidationResult result, string expectedCode)
    {
        result.IsValid.ShouldBeFalse();
        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldContain(expectedCode, $"errors were: {Codes(result)}");
    }

    [Fact]
    public void Validate_WhenCommandIsWellFormed_ShouldPass()
    {
        var result = _sut.Validate(With());

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenEmailIsBlank_ShouldFailAsRequired(string email)
    {
        var result = _sut.Validate(With(email: email));

        ShouldFailWith(result, ErrorCatalog.UserEmailRequired);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("ada@")]
    [InlineData("@wallet.dev")]
    [InlineData("ada@@wallet.dev")]
    [InlineData("ada wallet@dev")]
    [InlineData("ada@wallet dev")]
    public void Validate_WhenEmailIsMalformed_ShouldFailAsInvalid(string email)
    {
        var result = _sut.Validate(With(email: email));

        ShouldFailWith(result, ErrorCatalog.UserEmailInvalid);
    }

    [Fact]
    public void Validate_WhenEmailIsBlank_ShouldNotAlsoReportTheFormatRule()
    {
        var result = _sut.Validate(With(email: ""));

        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldNotContain(ErrorCatalog.UserEmailInvalid);
    }

    [Theory]
    [InlineData("ada@wallet.dev")]
    [InlineData("ada.lovelace+wallet@sub.domain.co.uk")]
    [InlineData("ADA@WALLET.DEV")]
    [InlineData("  ada@wallet.dev  ")]
    public void Validate_WhenEmailIsWellFormed_ShouldPass(string email)
    {
        var result = _sut.Validate(With(email: email));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenUsernameIsBlank_ShouldFailAsRequired(string username)
    {
        var result = _sut.Validate(With(username: username));

        ShouldFailWith(result, ErrorCatalog.UserUsernameRequired);
    }

    [Fact]
    public void Validate_WhenUsernameExceedsTheLimit_ShouldFailAsTooLong()
    {
        var result = _sut.Validate(With(username: new string('a', 101)));

        ShouldFailWith(result, ErrorCatalog.UserUsernameTooLong);
    }

    [Fact]
    public void Validate_WhenUsernameIsAtTheLimit_ShouldPass()
    {
        var result = _sut.Validate(With(username: new string('a', 100)));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenPasswordIsBlank_ShouldFailAsRequired(string password)
    {
        var result = _sut.Validate(With(password: password));

        ShouldFailWith(result, ErrorCatalog.UserPasswordRequired);
    }

    [Fact]
    public void Validate_WhenPasswordIsBlank_ShouldReportOnlyTheRequiredRule()
    {
        var result = _sut.Validate(With(password: ""));

        result
            .Errors.ShouldHaveSingleItem()
            .ErrorCode.ShouldBe(ErrorCatalog.UserPasswordRequired);
    }

    [Theory]
    [InlineData("Ab1")]
    [InlineData("Abc123")]
    [InlineData("Passw1r")]
    public void Validate_WhenPasswordIsShorterThanEight_ShouldFailAsTooShort(
        string password
    )
    {
        var result = _sut.Validate(With(password: password));

        ShouldFailWith(result, ErrorCatalog.UserPasswordTooShort);
    }

    [Fact]
    public void Validate_WhenPasswordHasExactlyEightValidCharacters_ShouldPass()
    {
        var result = _sut.Validate(With(password: "Passw0rd"));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Theory]
    [InlineData("passw0rdnouppercase")]
    [InlineData("1234567890abcdef")]
    public void Validate_WhenPasswordHasNoUppercase_ShouldFail(string password)
    {
        var result = _sut.Validate(With(password: password));

        ShouldFailWith(result, ErrorCatalog.UserPasswordMissingUppercase);
    }

    [Theory]
    [InlineData("PASSW0RDNOLOWERCASE")]
    [InlineData("1234567890ABCDEF")]
    public void Validate_WhenPasswordHasNoLowercase_ShouldFail(string password)
    {
        var result = _sut.Validate(With(password: password));

        ShouldFailWith(result, ErrorCatalog.UserPasswordMissingLowercase);
    }

    [Theory]
    [InlineData("PasswordNoDigits")]
    [InlineData("OnlyLettersHere")]
    public void Validate_WhenPasswordHasNoDigit_ShouldFail(string password)
    {
        var result = _sut.Validate(With(password: password));

        ShouldFailWith(result, ErrorCatalog.UserPasswordMissingDigit);
    }

    [Fact]
    public void Validate_WhenPasswordFailsEveryStrengthRule_ShouldReportAllOfThem()
    {
        var result = _sut.Validate(With(password: "---"));

        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldBe(
                [
                    ErrorCatalog.UserPasswordTooShort,
                    ErrorCatalog.UserPasswordMissingUppercase,
                    ErrorCatalog.UserPasswordMissingLowercase,
                    ErrorCatalog.UserPasswordMissingDigit,
                ],
                ignoreOrder: true
            );
    }

    [Theory]
    [InlineData("Str0ngPassword")]
    [InlineData("aB3aaaaa")]
    [InlineData("Sup3r-S3cret_Pwd!")]
    [InlineData("SenhaF0rteComAcentuação")]
    public void Validate_WhenPasswordMeetsEveryRule_ShouldPass(string password)
    {
        var result = _sut.Validate(With(password: password));

        result.IsValid.ShouldBeTrue(Codes(result));
    }

    [Fact]
    public void Validate_WhenEveryFieldIsInvalid_ShouldReportOnePerField()
    {
        var result = _sut.Validate(With(email: "nope", username: "", password: ""));

        result
            .Errors.Select(e => e.ErrorCode)
            .ShouldBe(
                [
                    ErrorCatalog.UserEmailInvalid,
                    ErrorCatalog.UserUsernameRequired,
                    ErrorCatalog.UserPasswordRequired,
                ],
                ignoreOrder: true
            );
    }
}
