using Shouldly;
using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;
using Wallet.Organization.Domain.Models.v1;

namespace Wallet.Organization.Tests.Unit.Domain.Models.v1;

public sealed class CardModelTest
{
    private const int NicknameMaxLength = 100;
    private const string ArabicIndicDigits = "١٢٣٤";

    private static readonly Guid UserId = Guid.Parse(
        "11111111-1111-1111-1111-111111111111"
    );
    private static readonly Guid PersistedCardId = Guid.Parse(
        "22222222-2222-2222-2222-222222222222"
    );

    private static BankModel Issuer() =>
        BankModel.Create(name: "Nubank", card: CardType.Physical);

    private static CardModel Create(
        string nickname = "main card",
        string? lastFourDigits = null,
        int closingDay = 28,
        int dueDay = 5,
        Guid? userId = null
    ) =>
        CardModel.Create(
            userId: userId ?? UserId,
            nickname: nickname,
            network: CardNetwork.Visa,
            type: CardType.Physical,
            issuer: Issuer(),
            closingDay: closingDay,
            dueDay: dueDay,
            lastFourDigits: lastFourDigits
        );

    [Fact]
    public void Create_WhenUserIdIsEmpty_ShouldThrowCardUserRequired()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            Create(userId: Guid.Empty)
        );

        exception.ParamName.ShouldBe("userId");
        exception.Message.ShouldStartWith(ErrorCatalog.CardUserRequired);
    }

    [Fact]
    public void Create_WhenIssuerIsMissing_ShouldThrowCardIssuerRequired()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            CardModel.Create(
                userId: UserId,
                nickname: "main card",
                network: CardNetwork.Visa,
                type: CardType.Physical,
                issuer: null!,
                closingDay: 28,
                dueDay: 5
            )
        );

        exception.ParamName.ShouldBe("issuer");
        exception.Message.ShouldStartWith(ErrorCatalog.CardIssuerRequired);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenNicknameIsBlank_ShouldThrowCardNicknameRequired(
        string nickname
    )
    {
        var exception = Should.Throw<ArgumentException>(() =>
            Create(nickname: nickname)
        );

        exception.ParamName.ShouldBe("nickname");
        exception.Message.ShouldStartWith(ErrorCatalog.CardNicknameRequired);
    }

    [Fact]
    public void Create_WhenNicknameExceedsMaximumLength_ShouldThrowCardNicknameTooLong()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            Create(nickname: new string('a', NicknameMaxLength + 1))
        );

        exception.ParamName.ShouldBe("nickname");
        exception.Message.ShouldStartWith(ErrorCatalog.CardNicknameTooLong);
    }

    [Fact]
    public void Create_WhenNicknameIsAtMaximumLength_ShouldKeepIt()
    {
        var nickname = new string('a', NicknameMaxLength);

        Create(nickname: nickname).Nickname.ShouldBe(nickname);
    }

    [Fact]
    public void Create_ShouldTrimTheNickname()
    {
        Create(nickname: "  main card  ").Nickname.ShouldBe("main card");
    }

    [Fact]
    public void Create_WhenLastFourDigitsIsOmitted_ShouldLeaveItNull()
    {
        Create().LastFourDigits.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenLastFourDigitsIsBlank_ShouldNormalizeToNull(
        string lastFourDigits
    )
    {
        Create(lastFourDigits: lastFourDigits).LastFourDigits.ShouldBeNull();
    }

    [Fact]
    public void Create_WhenLastFourDigitsStartsWithZero_ShouldPreserveTheLeadingZero()
    {
        Create(lastFourDigits: "0042").LastFourDigits.ShouldBe("0042");
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("12a4")]
    [InlineData("12 4")]
    [InlineData(ArabicIndicDigits)]
    public void Create_WhenLastFourDigitsIsNotFourAsciiDigits_ShouldThrowCardLastFourDigitsInvalid(
        string lastFourDigits
    )
    {
        var exception = Should.Throw<ArgumentException>(() =>
            Create(lastFourDigits: lastFourDigits)
        );

        exception.ParamName.ShouldBe("lastFourDigits");
        exception.Message.ShouldStartWith(ErrorCatalog.CardLastFourDigitsInvalid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Create_WhenClosingDayIsOutOfRange_ShouldThrowCardClosingDayInvalid(
        int closingDay
    )
    {
        var exception = Should.Throw<ArgumentException>(() =>
            Create(closingDay: closingDay)
        );

        exception.ParamName.ShouldBe("closingDay");
        exception.Message.ShouldStartWith(ErrorCatalog.CardClosingDayInvalid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Create_WhenDueDayIsOutOfRange_ShouldThrowCardDueDayInvalid(int dueDay)
    {
        var exception = Should.Throw<ArgumentException>(() => Create(dueDay: dueDay));

        exception.ParamName.ShouldBe("dueDay");
        exception.Message.ShouldStartWith(ErrorCatalog.CardDueDayInvalid);
    }

    [Fact]
    public void Create_ShouldGenerateAnId()
    {
        Create().Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void Restore_ShouldKeepTheProvidedId()
    {
        var card = CardModel.Restore(
            id: PersistedCardId,
            userId: UserId,
            nickname: "main card",
            network: CardNetwork.Elo,
            type: CardType.Virtual,
            issuer: Issuer(),
            closingDay: 20,
            dueDay: 28,
            lastFourDigits: "0042"
        );

        card.Id.ShouldBe(PersistedCardId);
        card.LastFourDigits.ShouldBe("0042");
    }

    [Fact]
    public void UpdateDetails_ShouldReplaceTheMutableDetails()
    {
        var card = Create(lastFourDigits: "0042");

        card.UpdateDetails(
            nickname: "  travel card  ",
            network: CardNetwork.Mastercard,
            type: CardType.Virtual,
            closingDay: 10,
            dueDay: 17,
            lastFourDigits: "0007"
        );

        card.Nickname.ShouldBe("travel card");
        card.Network.ShouldBe(CardNetwork.Mastercard);
        card.Type.ShouldBe(CardType.Virtual);
        card.ClosingDay.ShouldBe(10);
        card.DueDay.ShouldBe(17);
        card.LastFourDigits.ShouldBe("0007");
    }

    [Fact]
    public void UpdateDetails_ShouldNotChangeTheOwner()
    {
        var card = Create();

        card.UpdateDetails(
            nickname: "travel card",
            network: CardNetwork.Mastercard,
            type: CardType.Virtual,
            closingDay: 10,
            dueDay: 17,
            lastFourDigits: null
        );

        card.UserId.ShouldBe(UserId);
    }

    [Fact]
    public void UpdateDetails_WhenNicknameIsBlank_ShouldThrowCardNicknameRequired()
    {
        var card = Create();

        var exception = Should.Throw<ArgumentException>(() =>
            card.UpdateDetails(
                nickname: "   ",
                network: CardNetwork.Visa,
                type: CardType.Physical,
                closingDay: 28,
                dueDay: 5,
                lastFourDigits: null
            )
        );

        exception.ParamName.ShouldBe("nickname");
        exception.Message.ShouldStartWith(ErrorCatalog.CardNicknameRequired);
    }

    [Fact]
    public void UpdateDetails_WhenClosingDayIsOutOfRange_ShouldKeepTheCurrentDetails()
    {
        var card = Create(nickname: "main card", closingDay: 28);

        Should.Throw<ArgumentException>(() =>
            card.UpdateDetails(
                nickname: "travel card",
                network: CardNetwork.Mastercard,
                type: CardType.Virtual,
                closingDay: 32,
                dueDay: 5,
                lastFourDigits: null
            )
        );

        card.Nickname.ShouldBe("main card");
        card.ClosingDay.ShouldBe(28);
    }

    [Fact]
    public void SetIssuer_WhenIssuerIsMissing_ShouldThrowCardIssuerRequired()
    {
        var card = Create();

        var exception = Should.Throw<ArgumentException>(() => card.SetIssuer(null!));

        exception.ParamName.ShouldBe("issuer");
        exception.Message.ShouldStartWith(ErrorCatalog.CardIssuerRequired);
    }

    [Fact]
    public void SetIssuer_ShouldReplaceTheCurrentIssuer()
    {
        var card = Create();
        var replacement = BankModel.Create(name: "Itau", card: CardType.Physical);

        card.SetIssuer(replacement);

        card.Issuer.ShouldBeSameAs(replacement);
    }
}
