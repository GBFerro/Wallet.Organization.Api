using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RecurrenceType
{
    None = -1,
    OneTime,
    Daily,
    Weekly,
    Monthly,
    Yearly,
    Custom,
}
