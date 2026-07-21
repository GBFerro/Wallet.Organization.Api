using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum.v1;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Role
{
    Admin = 1,
    User = 2,
}
