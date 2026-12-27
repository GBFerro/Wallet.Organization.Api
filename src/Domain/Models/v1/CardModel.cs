using Wallet.Organization.CrossCutting.Exceptions.Configuration;
using Wallet.Organization.Domain.Enum;

namespace Wallet.Organization.Domain.Models.v1;

public sealed class CardModel
{
    private const int NicknameMaxLength = 100;
    private const int LastFourDigitsLength = 4;
    private const int FirstDayOfMonth = 1;
    private const int LastDayOfMonth = 31;

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Nickname { get; private set; } = null!;

    public string? LastFourDigits { get; private set; }

    public CardNetwork Network { get; private set; }

    public CardType Type { get; private set; }

    public BankModel Issuer { get; private set; } = null!;

    public int ClosingDay { get; private set; }

    public int DueDay { get; private set; }

    private CardModel(
        Guid userId,
        string nickname,
        string? lastFourDigits,
        CardNetwork network,
        CardType type,
        BankModel issuer,
        int closingDay,
        int dueDay
    )
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Nickname = nickname;
        LastFourDigits = lastFourDigits;
        Network = network;
        Type = type;
        Issuer = issuer;
        ClosingDay = closingDay;
        DueDay = dueDay;
    }

    public static CardModel Create(
        Guid userId,
        string nickname,
        CardNetwork network,
        CardType type,
        BankModel issuer,
        int closingDay,
        int dueDay,
        string? lastFourDigits = null
    )
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(ErrorCatalog.CardUserRequired, nameof(userId));
        }

        if (issuer is null)
        {
            throw new ArgumentException(
                ErrorCatalog.CardIssuerRequired,
                nameof(issuer)
            );
        }

        var normalizedLastFourDigits = NormalizeLastFourDigits(lastFourDigits);

        Validate(nickname, normalizedLastFourDigits, closingDay, dueDay);

        return new CardModel(
            userId,
            nickname.Trim(),
            normalizedLastFourDigits,
            network,
            type,
            issuer,
            closingDay,
            dueDay
        );
    }

    public static CardModel Restore(
        Guid id,
        Guid userId,
        string nickname,
        CardNetwork network,
        CardType type,
        BankModel issuer,
        int closingDay,
        int dueDay,
        string? lastFourDigits = null
    ) =>
        new(
            userId,
            nickname.Trim(),
            NormalizeLastFourDigits(lastFourDigits),
            network,
            type,
            issuer,
            closingDay,
            dueDay
        )
        {
            Id = id,
        };

    public void UpdateDetails(
        string nickname,
        CardNetwork network,
        CardType type,
        int closingDay,
        int dueDay,
        string? lastFourDigits
    )
    {
        var normalizedLastFourDigits = NormalizeLastFourDigits(lastFourDigits);

        Validate(nickname, normalizedLastFourDigits, closingDay, dueDay);

        Nickname = nickname.Trim();
        LastFourDigits = normalizedLastFourDigits;
        Network = network;
        Type = type;
        ClosingDay = closingDay;
        DueDay = dueDay;
    }

    public void SetIssuer(BankModel issuer) =>
        Issuer =
            issuer
            ?? throw new ArgumentException(
                ErrorCatalog.CardIssuerRequired,
                nameof(issuer)
            );

    private static void Validate(
        string nickname,
        string? lastFourDigits,
        int closingDay,
        int dueDay
    )
    {
        if (string.IsNullOrWhiteSpace(nickname))
        {
            throw new ArgumentException(
                ErrorCatalog.CardNicknameRequired,
                nameof(nickname)
            );
        }

        if (nickname.Trim().Length > NicknameMaxLength)
        {
            throw new ArgumentException(
                ErrorCatalog.CardNicknameTooLong,
                nameof(nickname)
            );
        }

        if (
            lastFourDigits is not null
            && (
                lastFourDigits.Length != LastFourDigitsLength
                || !lastFourDigits.All(char.IsAsciiDigit)
            )
        )
        {
            throw new ArgumentException(
                ErrorCatalog.CardLastFourDigitsInvalid,
                nameof(lastFourDigits)
            );
        }

        if (closingDay is < FirstDayOfMonth or > LastDayOfMonth)
        {
            throw new ArgumentException(
                ErrorCatalog.CardClosingDayInvalid,
                nameof(closingDay)
            );
        }

        if (dueDay is < FirstDayOfMonth or > LastDayOfMonth)
        {
            throw new ArgumentException(ErrorCatalog.CardDueDayInvalid, nameof(dueDay));
        }
    }

    private static string? NormalizeLastFourDigits(string? lastFourDigits) =>
        string.IsNullOrWhiteSpace(lastFourDigits) ? null : lastFourDigits.Trim();
}
