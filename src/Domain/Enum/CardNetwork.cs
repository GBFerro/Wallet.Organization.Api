using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CardNetwork
{
    None = -1,
    Visa,
    Mastercard,
    Elo,
    AmericanExpress,
    Hipercard,
    DinersClub,
    Other,
}
