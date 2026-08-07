using System.Text.Json.Serialization;

namespace Wallet.Organization.Domain.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Period
{
    None = -1,
    RestOfQuarter = 1,
    RestOfSemester = 2,
    RestOfYear = 3,

    NextThreeMonths = 10,
    NextSixMonths = 11,
    NextTwelveMonths = 12,
}
