using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum.v1;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RecurrenceEnum
{
    None = -1,
    OneTime,
    Daily,
    Weekly,
    Monthly,
    Yearly,
    Custom,
}
