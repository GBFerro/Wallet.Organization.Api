using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CardType
{
    None = -1,
    Physical,
    Virtual,
    Prepaid,
    NonStop,
    Ticket,
}
